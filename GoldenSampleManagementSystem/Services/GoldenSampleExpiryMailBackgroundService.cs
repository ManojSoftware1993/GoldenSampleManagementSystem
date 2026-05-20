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
            Subject = $"Golden Sample Expiring Soon Reminder - {DateTime.Now:dd-MM-yyyy}",
            Body = body,
            IsBodyHtml = true
        };

        message.To.Add("Sharath_G@foxlink.com");

        await client.SendMailAsync(message);
    }

    private string BuildMailBody(List<ExpiringGoldenSampleDto> records)
    {
        var sb = new StringBuilder();

        sb.Append(@"
        <html>
        <body style='font-family:Arial, sans-serif;'>
            <h2 style='color:#0f172a;'>Golden Sample Expiring Soon Reminder</h2>
            <p>Please find below golden samples which are going to expire soon.</p>

            <table border='1' cellpadding='8' cellspacing='0' style='border-collapse:collapse;width:100%;font-size:13px;'>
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
                        <th>DRI</th>
                        <th>Status</th>
                    </tr>
                </thead>
                <tbody>
        ");

        int sno = 1;

        foreach (var item in records)
        {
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
                    <td>{item.Dri}</td>
                    <td>{item.Status}</td>
                </tr>
            ");
        }

        sb.Append(@"
                </tbody>
            </table>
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
            ExpiryAt <= GETDATE()
            AND (
                LastExpiredReminderSentDate IS NULL
                OR LastExpiredReminderSentDate < CAST(GETDATE() AS DATE)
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
            Subject = $"Golden Sample Expired Alert - {DateTime.Now:dd-MM-yyyy}",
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
    <body style='font-family:Arial,sans-serif;'>

        <h2 style='color:red;'>
            Golden Sample Expired Alert
        </h2>

        <p>
            Below golden samples are expired.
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
                        <th>DRI</th>
                        <th>Status</th>
                </tr>
            </thead>

            <tbody>
    ");

        int sno = 1;

        foreach (var item in records)
        {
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
                <td>{item.Dri}</td>
                <td style='color:red;font-weight:bold;'>
                    Expired
                </td>
            </tr>
        ");
        }

        sb.Append(@"
            </tbody>
        </table>

        <br/>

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