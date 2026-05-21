using GoldenSampleManagementSystem.Models;
using Microsoft.Data.SqlClient;

namespace GoldenSampleManagementSystem.Services
{
    public class GoldenSampleService
    {
        private readonly string _connectionString;

        public GoldenSampleService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        }

        public async Task SaveAsync(GoldenSample sample)
        {
            sample.CreatedAt = sample.CreatedAt.Date.Add(DateTime.Now.TimeOfDay);

            sample.ShelfLifeDays = 90;

            sample.ExpiringSoonAt = sample.CreatedAt.AddDays(83);

            sample.ExpiryAt = sample.CreatedAt.AddDays(90);

            sample.Status = "Active";

            sample.IsCurrent = true;

            using SqlConnection con = new SqlConnection(_connectionString);

            await con.OpenAsync();

            string updateOldQuery = @"
                UPDATE GoldenSamples
                SET
                    IsCurrent = 0,
                    Status = 'Active',
                    TrackingStatus = 'Active'
                WHERE
                    GoldenSampleNumber = @GoldenSampleNumber
                    AND GoldenSampleName = @GoldenSampleName
                    AND IsCurrent = 1";

            using (SqlCommand updateCmd = new SqlCommand(updateOldQuery, con))
            {
                updateCmd.Parameters.AddWithValue("@GoldenSampleNumber", sample.GoldenSampleNumber);
                updateCmd.Parameters.AddWithValue("@GoldenSampleName", sample.GoldenSampleName);
                await updateCmd.ExecuteNonQueryAsync();
            }

            string insertQuery = @"
        INSERT INTO GoldenSamples
        (
            Project,
            Line,
            StationName,
            GoldenSampleNumber,
            GoldenSampleName,
            SerialNumber,
            DRI,
            CreatedAt,
            ShelfLifeDays,
            ExpiringSoonAt,
            ExpiryAt,
            Status,
            IsCurrent,
            TrackingStatus
        )
        VALUES
        (
            @Project,
            @Line,
            @StationName,
            @GoldenSampleNumber,
            @GoldenSampleName,
            @SerialNumber,
            @DRI,
            @CreatedAt,
            @ShelfLifeDays,
            @ExpiringSoonAt,
            @ExpiryAt,
            @Status,
            @IsCurrent,
            @TrackingStatus
        )";

            using SqlCommand cmd = new SqlCommand(insertQuery, con);
            cmd.Parameters.AddWithValue("@Project", sample.Project);
            cmd.Parameters.AddWithValue("@Line", sample.Line);
            cmd.Parameters.AddWithValue("@StationName", sample.StationName);
            cmd.Parameters.AddWithValue("@GoldenSampleNumber", sample.GoldenSampleNumber);
            cmd.Parameters.AddWithValue("@GoldenSampleName", sample.GoldenSampleName);
            cmd.Parameters.AddWithValue("@SerialNumber", sample.SerialNumber);
            cmd.Parameters.AddWithValue("@DRI", sample.DRI);
            cmd.Parameters.AddWithValue("@CreatedAt", sample.CreatedAt);
            cmd.Parameters.AddWithValue("@ShelfLifeDays", sample.ShelfLifeDays);
            cmd.Parameters.AddWithValue("@ExpiringSoonAt", sample.ExpiringSoonAt);
            cmd.Parameters.AddWithValue("@ExpiryAt", sample.ExpiryAt);
            cmd.Parameters.AddWithValue("@Status", sample.Status);
            cmd.Parameters.AddWithValue("@IsCurrent", sample.IsCurrent);
            cmd.Parameters.AddWithValue("@TrackingStatus", DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
        }
        //public async Task SaveAsync(GoldenSample sample)
        //{
        //    sample.CreatedAt = sample.CreatedAt.Date.Add(DateTime.Now.TimeOfDay);
        //    sample.ShelfLifeDays = 90;
        //    sample.ExpiringSoonAt = sample.CreatedAt.AddDays(83);
        //    sample.ExpiryAt = sample.CreatedAt.AddDays(90);
        //    sample.Status = "Active";

        //    using SqlConnection con = new SqlConnection(_connectionString);

        //    string query = @"
        //        INSERT INTO GoldenSamples
        //        (
        //            Project,
        //            Line,
        //            StationName,
        //            GoldenSampleNumber,
        //            GoldenSampleName,
        //            SerialNumber,
        //            DRI,
        //            CreatedAt,
        //            ShelfLifeDays,
        //            ExpiringSoonAt,
        //            ExpiryAt,
        //            Status
        //        )
        //        VALUES
        //        (
        //            @Project,
        //            @Line,
        //            @StationName,
        //            @GoldenSampleNumber,
        //            @GoldenSampleName,
        //            @SerialNumber,
        //            @DRI,
        //            @CreatedAt,
        //            @ShelfLifeDays,
        //            @ExpiringSoonAt,
        //            @ExpiryAt,
        //            @Status
        //        )";

        //    using SqlCommand cmd = new SqlCommand(query, con);

        //    cmd.Parameters.AddWithValue("@Project", sample.Project);
        //    cmd.Parameters.AddWithValue("@Line", sample.Line);
        //    cmd.Parameters.AddWithValue("@StationName", sample.StationName);
        //    cmd.Parameters.AddWithValue("@GoldenSampleNumber", sample.GoldenSampleNumber);
        //    cmd.Parameters.AddWithValue("@GoldenSampleName", sample.GoldenSampleName);
        //    cmd.Parameters.AddWithValue("@SerialNumber", sample.SerialNumber);
        //    cmd.Parameters.AddWithValue("@DRI", sample.DRI);
        //    cmd.Parameters.AddWithValue("@CreatedAt", sample.CreatedAt);
        //    cmd.Parameters.AddWithValue("@ShelfLifeDays", sample.ShelfLifeDays);
        //    cmd.Parameters.AddWithValue("@ExpiringSoonAt", sample.ExpiringSoonAt);
        //    cmd.Parameters.AddWithValue("@ExpiryAt", sample.ExpiryAt);
        //    cmd.Parameters.AddWithValue("@Status", sample.Status);

        //    await con.OpenAsync();
        //    await cmd.ExecuteNonQueryAsync();
        //}

        public async Task UpdateStatusesAsync()
        {
            using SqlConnection con = new SqlConnection(_connectionString);
            string query = @"
        UPDATE GoldenSamples
        SET Status =
            CASE
                WHEN GETDATE() >= ExpiryAt THEN 'Expired'
                WHEN GETDATE() >= ExpiringSoonAt THEN 'Expiring Soon'
                ELSE 'Active'
            END
        WHERE IsCurrent = 1";
            using SqlCommand cmd = new SqlCommand(query, con);
            await con.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
        }

        //public async Task UpdateStatusesAsync()
        //{
        //    using SqlConnection con = new SqlConnection(_connectionString);

        //    string query = @"
        //        UPDATE GoldenSamples
        //        SET Status =
        //            CASE
        //                WHEN GETDATE() >= ExpiryAt THEN 'Expired'
        //                WHEN GETDATE() >= ExpiringSoonAt THEN 'Expiring Soon'
        //                ELSE 'Active'
        //            END";

        //    using SqlCommand cmd = new SqlCommand(query, con);

        //    await con.OpenAsync();
        //    await cmd.ExecuteNonQueryAsync();
        //}

        public async Task<DashboardViewModel> GetDashboardDataAsync()
        {
            await UpdateStatusesAsync();

            DashboardViewModel model = new DashboardViewModel();

            using SqlConnection con = new SqlConnection(_connectionString);

            string countQuery = @"
        SELECT
            COUNT(*) AS TotalSamples,
            SUM(CASE WHEN Status = 'Active' THEN 1 ELSE 0 END) AS ActiveSamples,
            SUM(CASE WHEN Status = 'Expiring Soon' THEN 1 ELSE 0 END) AS ExpiringSoonSamples,
            SUM(CASE WHEN Status = 'Expired' THEN 1 ELSE 0 END) AS ExpiredSamples
        FROM GoldenSamples";

            using SqlCommand countCmd = new SqlCommand(countQuery, con);

            await con.OpenAsync();

            using SqlDataReader countReader = await countCmd.ExecuteReaderAsync();

            if (await countReader.ReadAsync())
            {
                model.TotalSamples = countReader["TotalSamples"] == DBNull.Value ? 0 : Convert.ToInt32(countReader["TotalSamples"]);
                model.ActiveSamples = countReader["ActiveSamples"] == DBNull.Value ? 0 : Convert.ToInt32(countReader["ActiveSamples"]);
                model.ExpiringSoonSamples = countReader["ExpiringSoonSamples"] == DBNull.Value ? 0 : Convert.ToInt32(countReader["ExpiringSoonSamples"]);
                model.ExpiredSamples = countReader["ExpiredSamples"] == DBNull.Value ? 0 : Convert.ToInt32(countReader["ExpiredSamples"]);
            }

            await countReader.CloseAsync();

            string listQuery = @"
        SELECT *
        FROM GoldenSamples
        WHERE Status IN ('Expired', 'Expiring Soon')
        ORDER BY ExpiryAt ASC";

            using SqlCommand listCmd = new SqlCommand(listQuery, con);

            using SqlDataReader reader = await listCmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                GoldenSample sample = new GoldenSample
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Project = reader["Project"].ToString()!,
                    Line = reader["Line"].ToString()!,
                    StationName = reader["StationName"].ToString()!,
                    GoldenSampleNumber = reader["GoldenSampleNumber"].ToString()!,
                    GoldenSampleName = reader["GoldenSampleName"].ToString()!,
                    SerialNumber = reader["SerialNumber"].ToString()!,
                    DRI = reader["DRI"].ToString()!,
                    CreatedAt = Convert.ToDateTime(reader["CreatedAt"]),
                    ShelfLifeDays = Convert.ToInt32(reader["ShelfLifeDays"]),
                    ExpiringSoonAt = Convert.ToDateTime(reader["ExpiringSoonAt"]),
                    ExpiryAt = Convert.ToDateTime(reader["ExpiryAt"]),
                    Status = reader["Status"].ToString()!
                };

                if (sample.Status == "Expired")
                {
                    model.ExpiredSamplesList.Add(sample);
                }
                else if (sample.Status == "Expiring Soon")
                {
                    model.ExpiringSoonSamplesList.Add(sample);
                }
            }

            return model;
        }

        public async Task<List<GoldenSample>> GetAllSamplesAsync()
        {
            await UpdateStatusesAsync();

            List<GoldenSample> samples = new List<GoldenSample>();

            using SqlConnection con = new SqlConnection(_connectionString);

            string query = @"
                SELECT *
                FROM GoldenSamples
                WHERE IsCurrent = 1
                ORDER BY CreatedAt DESC";

            using SqlCommand cmd = new SqlCommand(query, con);

            await con.OpenAsync();

            using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                samples.Add(new GoldenSample
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Project = reader["Project"].ToString()!,
                    Line = reader["Line"].ToString()!,
                    StationName = reader["StationName"].ToString()!,
                    GoldenSampleNumber = reader["GoldenSampleNumber"].ToString()!,
                    GoldenSampleName = reader["GoldenSampleName"].ToString()!,
                    SerialNumber = reader["SerialNumber"].ToString()!,
                    DRI = reader["DRI"].ToString()!,
                    CreatedAt = Convert.ToDateTime(reader["CreatedAt"]),
                    ShelfLifeDays = Convert.ToInt32(reader["ShelfLifeDays"]),
                    ExpiringSoonAt = Convert.ToDateTime(reader["ExpiringSoonAt"]),
                    ExpiryAt = Convert.ToDateTime(reader["ExpiryAt"]),
                    Status = reader["Status"].ToString()!
                });
            }

            return samples;
        }

        public async Task<List<GoldenSample>> GetTrackingSamplesAsync()
        {
            List<GoldenSample> samples = new List<GoldenSample>();

            using SqlConnection con = new SqlConnection(_connectionString);

            string query = @"
        SELECT *
        FROM GoldenSamples
        WHERE IsCurrent = 0
        ORDER BY CreatedAt DESC";

            using SqlCommand cmd = new SqlCommand(query, con);

            await con.OpenAsync();

            using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                samples.Add(new GoldenSample
                {
                    Id = Convert.ToInt32(reader["Id"]),

                    Project = reader["Project"].ToString()!,

                    Line = reader["Line"].ToString()!,

                    StationName = reader["StationName"].ToString()!,

                    GoldenSampleNumber = reader["GoldenSampleNumber"].ToString()!,

                    GoldenSampleName = reader["GoldenSampleName"].ToString()!,

                    SerialNumber = reader["SerialNumber"].ToString()!,

                    DRI = reader["DRI"].ToString()!,

                    CreatedAt = Convert.ToDateTime(reader["CreatedAt"]),

                    ShelfLifeDays = Convert.ToInt32(reader["ShelfLifeDays"]),

                    ExpiringSoonAt = Convert.ToDateTime(reader["ExpiringSoonAt"]),

                    ExpiryAt = Convert.ToDateTime(reader["ExpiryAt"]),

                    Status = "Active"
                });
            }

            return samples;
        }
    }
}