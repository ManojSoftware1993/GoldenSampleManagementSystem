using GoldenSampleManagementSystem.Models;
using Microsoft.Data.SqlClient;
using System.Net.Mail;
using System.Text;

public class GoldenSampleExpiryMailBackgroundService : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<GoldenSampleExpiryMailBackgroundService> _logger;

    public GoldenSampleExpiryMailBackgroundService(
        IConfiguration configuration,
        ILogger<GoldenSampleExpiryMailBackgroundService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    private async Task SendExpiringSoonMailsAsync()
    {
        var records = new List<ExpiringGoldenSampleDto>();

        string connectionString = _configuration.GetConnectionString("DefaultConnection");

        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        string query = @"
            SELECT 
                Id,
                Project,
                Line,
                StationName,
                CreatedAt,
                GoldenSampleNumber,
                GoldenSampleName,
                SerialNumber,
                ShelfLifeDays,
                ExpiringSoonAt,
                ExpiryAt,
                Dri,
                Status
            FROM GoldenSamples
            WHERE 
                ExpiringSoonAt <= GETDATE()
                AND ExpiryAt > GETDATE()
                AND CAST(GETDATE() AS DATE) < CAST(ExpiryAt AS DATE)
                AND Status <> 'Expired'
                AND (
                    LastExpiringReminderSentDate IS NULL
                    OR LastExpiringReminderSentDate < CAST(GETDATE() AS DATE)
                )
            ORDER BY ExpiryAt ASC;
        ";

        using var command = new SqlCommand(query, connection);
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            records.Add(new ExpiringGoldenSampleDto
            {
                Id = Convert.ToInt32(reader["Id"]),
                Project = reader["Project"]?.ToString(),
                Line = reader["Line"]?.ToString(),
                StationName = reader["StationName"]?.ToString(),
                CreatedAt = Convert.ToDateTime(reader["CreatedAt"]),
                GoldenSampleNumber = reader["GoldenSampleNumber"]?.ToString(),
                GoldenSampleName = reader["GoldenSampleName"]?.ToString(),
                SerialNumber = reader["SerialNumber"]?.ToString(),
                ShelfLifeDays = Convert.ToInt32(reader["ShelfLifeDays"]),
                ExpiringSoonAt = Convert.ToDateTime(reader["ExpiringSoonAt"]),
                ExpiryAt = Convert.ToDateTime(reader["ExpiryAt"]),
                Dri = reader["Dri"]?.ToString(),
                Status = reader["Status"]?.ToString()
            });
        }

        await reader.CloseAsync();

        if (!records.Any())
            return;

        await SendMailAsync(records);

        foreach (var item in records)
        {
            string updateQuery = @"
                UPDATE GoldenSamples
                SET LastExpiringReminderSentDate = CAST(GETDATE() AS DATE)
                WHERE Id = @Id;
            ";

            using var updateCommand = new SqlCommand(updateQuery, connection);
            updateCommand.Parameters.AddWithValue("@Id", item.Id);
            await updateCommand.ExecuteNonQueryAsync();
        }

        _logger.LogInformation("Golden sample expiry reminder mail sent successfully.");
    }


    private async Task SendMailAsync(List<ExpiringGoldenSampleDto> records)
    {
        var smtp = _configuration.GetSection("SmtpSettings");

        string host = smtp["Host"];
        int port = Convert.ToInt32(smtp["Port"]);
        bool enableSsl = Convert.ToBoolean(smtp["EnableSsl"]);
        string senderEmail = smtp["SenderEmail"];
        string senderName = smtp["SenderName"];

        int minDaysLeft = records.Min(x =>
            Math.Max(0, (x.ExpiryAt.Date - DateTime.Now.Date).Days));

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = true
        };

        var body = BuildMailBody(records);

        using var message = new MailMessage
        {
            From = new MailAddress(senderEmail, senderName),
            Subject = $"Alert: Golden Samples Expiry Due in {minDaysLeft} Days",
            Body = body,
            IsBodyHtml = true
        };

        message.To.Add("Sharath_G@foxlink.com");

        await client.SendMailAsync(message);
    }

    private string BuildMailBody(List<ExpiringGoldenSampleDto> records)
    {
        var sb = new StringBuilder();

        int minDaysLeft = records.Min(x =>
            Math.Max(0, (x.ExpiryAt.Date - DateTime.Now.Date).Days));

        sb.Append($@"
        <html>
        <body style='font-family:Arial,sans-serif;color:#1e293b;'>

            <h2 style='color:#0f172a;'>
                Golden Sample Expiry Reminder
            </h2>

            <p>Dear Team,</p>

            <p>
                This is to inform you that the below Golden Samples will expire in 
                <b style='color:#dc2626;'>{minDaysLeft} days</b>.
                Kindly review and take necessary action for replacement before the expiry date.
            </p>

            <p>
                <b>Days Left for Expiry:</b>
                <span style='color:#dc2626;font-weight:bold;'>{minDaysLeft} Days</span>
            </p>

            <table border='1'
                   cellpadding='8'
                   cellspacing='0'
                   style='border-collapse:collapse;width:100%;font-size:13px;'>

                <thead>
                    <tr style='background:#0f172a;color:white;'>
                        <th>S.No</th>
                        <th>Project</th>
                        <th>Line</th>
                        <th>Station Name</th>
                        <th>Creation Date</th>
                        <th>Golden Sample Number</th>
                        <th>Golden Sample Name</th>
                        <th>Serial Number</th>
                        <th>Shelf Life</th>
                        <th>Expiring Soon At</th>
                        <th>Expiry At</th>
                        <th>Days Left</th>
                        <th>DRI</th>
                        <th>Status</th>
                    </tr>
                </thead>

                <tbody>
        ");

                int sno = 1;

                foreach (var item in records)
                {
                    int daysLeft = Math.Max(0, (item.ExpiryAt.Date - DateTime.Now.Date).Days);

                    sb.Append($@"
                    <tr>
                        <td>{sno++}</td>
                        <td>{item.Project}</td>
                        <td>{item.Line}</td>
                        <td>{item.StationName}</td>
                        <td>{item.CreatedAt:dd-MM-yyyy hh:mm tt}</td>
                        <td>{item.GoldenSampleNumber}</td>
                        <td>{item.GoldenSampleName}</td>
                        <td>{item.SerialNumber}</td>
                        <td>{item.ShelfLifeDays} days</td>
                        <td>{item.ExpiringSoonAt:dd-MM-yyyy hh:mm tt}</td>
                        <td>{item.ExpiryAt:dd-MM-yyyy hh:mm tt}</td>
                        <td style='color:#dc2626;font-weight:bold;'>{daysLeft} Days</td>
                        <td>{item.Dri}</td>
                        <td style='color:#d97706;font-weight:bold;'>Expiring Soon</td>
                    </tr>
                    ");
                    }

                    sb.Append(@"
                    </tbody>
                </table>

                <br/>

                <p>
                    Regards,<br/>
                    Quality Team
                </p>

            </body>
            </html>
            ");

        return sb.ToString();
    }

    private async Task SendExpiredMailsAsync()
    {
        var records = new List<ExpiringGoldenSampleDto>();

        string connectionString = _configuration.GetConnectionString("DefaultConnection");

        using var connection = new SqlConnection(connectionString);

        await connection.OpenAsync();

        string query = @"
            SELECT 
                gs.Id,
                gs.Project,
                gs.Line,
                gs.StationName,
                gs.CreatedAt,
                gs.GoldenSampleNumber,
                gs.GoldenSampleName,
                gs.SerialNumber,
                gs.ShelfLifeDays,
                gs.ExpiringSoonAt,
                gs.ExpiryAt,
                gs.Dri,
                gs.Status
            FROM GoldenSamples gs
            WHERE 
                CAST(gs.ExpiryAt AS DATE) <= CAST(GETDATE() AS DATE)

                AND (
                    gs.LastExpiredReminderSentDate IS NULL
                    OR gs.LastExpiredReminderSentDate < CAST(GETDATE() AS DATE)
                )

                AND NOT EXISTS
                (
                    SELECT 1
                    FROM GoldenSamples newGs
                    WHERE 
                        newGs.Id <> gs.Id
                        AND LTRIM(RTRIM(newGs.GoldenSampleNumber)) = LTRIM(RTRIM(gs.GoldenSampleNumber))
                        AND LTRIM(RTRIM(newGs.GoldenSampleName)) = LTRIM(RTRIM(gs.GoldenSampleName))
                        AND CAST(newGs.ExpiryAt AS DATE) > CAST(GETDATE() AS DATE)
                        AND newGs.Status <> 'Expired'
                )

            ORDER BY gs.ExpiryAt ASC;
            ";

        using var command = new SqlCommand(query, connection);

        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            records.Add(new ExpiringGoldenSampleDto
            {
                Id = Convert.ToInt32(reader["Id"]),
                Project = reader["Project"]?.ToString(),
                Line = reader["Line"]?.ToString(),
                StationName = reader["StationName"]?.ToString(),
                CreatedAt = Convert.ToDateTime(reader["CreatedAt"]),
                GoldenSampleNumber = reader["GoldenSampleNumber"]?.ToString(),
                GoldenSampleName = reader["GoldenSampleName"]?.ToString(),
                SerialNumber = reader["SerialNumber"]?.ToString(),
                ShelfLifeDays = Convert.ToInt32(reader["ShelfLifeDays"]),
                ExpiringSoonAt = Convert.ToDateTime(reader["ExpiringSoonAt"]),
                ExpiryAt = Convert.ToDateTime(reader["ExpiryAt"]),
                Dri = reader["Dri"]?.ToString(),
                Status = "Expired"
            });
        }

        await reader.CloseAsync();

        if (!records.Any())
            return;

        await SendExpiredMailAsync(records);

        foreach (var item in records)
        {
            string updateQuery = @"
            UPDATE GoldenSamples
            SET 
                Status = 'Expired',
                LastExpiredReminderSentDate = CAST(GETDATE() AS DATE)
            WHERE Id = @Id;
        ";

            using var updateCommand = new SqlCommand(updateQuery, connection);

            updateCommand.Parameters.AddWithValue("@Id", item.Id);

            await updateCommand.ExecuteNonQueryAsync();
        }

        _logger.LogInformation("Expired mail sent successfully.");
    }


    private async Task SendExpiredMailAsync(List<ExpiringGoldenSampleDto> records)
    {
        var smtp = _configuration.GetSection("SmtpSettings");

        string host = smtp["Host"];
        int port = Convert.ToInt32(smtp["Port"]);
        bool enableSsl = Convert.ToBoolean(smtp["EnableSsl"]);
        string senderEmail = smtp["SenderEmail"];
        string senderName = smtp["SenderName"];

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = true
        };

        var body = BuildExpiredMailBody(records);

        using var message = new MailMessage
        {
            From = new MailAddress(senderEmail, senderName),
            Subject = "Alert: Expired Golden Samples - Immediate Action Required",
            Body = body,
            IsBodyHtml = true
        };

        message.To.Add("Sharath_G@foxlink.com");

        await client.SendMailAsync(message);
    }

    private string BuildExpiredMailBody(List<ExpiringGoldenSampleDto> records)
    {
        var sb = new StringBuilder();

        sb.Append(@"
        <html>
        <body style='font-family:Arial,sans-serif;color:#1e293b;'>

            <h2 style='color:#b91c1c;'>
                Golden Sample Expired Alert
            </h2>

            <p>Dear Team,</p>

            <p>
                This is to inform you that Golden Samples have reached their expiry dates.
                Kindly review the samples and replace the expired samples from the station
                to avoid quality issues.
            </p>

            <p>
                <b>Expired Golden Samples List:</b>
            </p>

            <table border='1'
                   cellpadding='8'
                   cellspacing='0'
                   style='border-collapse:collapse;width:100%;font-size:13px;'>

                <thead>
                    <tr style='background:#7f1d1d;color:white;'>
                        <th>S.No</th>
                        <th>Project</th>
                        <th>Line</th>
                        <th>Station Name</th>
                        <th>Creation Date</th>
                        <th>Golden Sample Number</th>
                        <th>Golden Sample Name</th>
                        <th>Serial Number</th>
                        <th>Shelf Life</th>
                        <th>Expiry At</th>
                        <th>Expired Days</th>
                        <th>DRI</th>
                        <th>Status</th>
                    </tr>
                </thead>

                <tbody>
        ");

                int sno = 1;

                foreach (var item in records)
                {
                    int expiredDays = Math.Max(0, (DateTime.Now.Date - item.ExpiryAt.Date).Days);

                    sb.Append($@"
                    <tr>
                        <td>{sno++}</td>
                        <td>{item.Project}</td>
                        <td>{item.Line}</td>
                        <td>{item.StationName}</td>
                        <td>{item.CreatedAt:dd-MM-yyyy hh:mm tt}</td>
                        <td>{item.GoldenSampleNumber}</td>
                        <td>{item.GoldenSampleName}</td>
                        <td>{item.SerialNumber}</td>
                        <td>{item.ShelfLifeDays} days</td>
                        <td>{item.ExpiryAt:dd-MM-yyyy hh:mm tt}</td>
                        <td style='color:#b91c1c;font-weight:bold;'>{expiredDays} Days</td>
                        <td>{item.Dri}</td>
                        <td style='color:red;font-weight:bold;'>Expired</td>
                    </tr>
                ");
                }

                sb.Append(@"
                </tbody>
            </table>

            <br/>

            <p>
                Regards,<br/>
                Quality Team
            </p>

        </body>
        </html>
        ");

        return sb.ToString();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SendExpiringSoonMailsAsync();

                await SendExpiredMailsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Mail sending failed");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }

}