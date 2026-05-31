using System.Data;
using System.IO;
using MySql.Data.MySqlClient;
using Oracle.ManagedDataAccess.Client;
using Npgsql;
using MailSender.Models;

namespace MailSender.Services;

/// <summary>
/// 数据库查询服务
/// </summary>
public class DatabaseService
{
    /// <summary>
    /// 测试数据库连接
    /// </summary>
    public async Task<(bool Success, string? Error)> TestConnectionAsync(DatabaseConfig config)
    {
        try
        {
            await Task.Run(() =>
            {
                using var connection = CreateConnection(config);
                connection.Open();
            });
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    /// <summary>
    /// 执行 SQL 查询，返回 DataTable
    /// </summary>
    public async Task<(bool Success, string? Error, DataTable? Data)> ExecuteQueryAsync(DatabaseConfig config, string sql)
    {
        try
        {
            var table = await Task.Run(() =>
            {
                using var connection = CreateConnection(config);
                connection.Open();

                using var command = connection.CreateCommand();
                command.CommandText = sql;
                command.CommandTimeout = 0; // 不限制超时

                using var reader = command.ExecuteReader();
                var dt = new DataTable();
                dt.Load(reader);
                return dt;
            });

            return (true, null, table);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, null);
        }
    }

    /// <summary>
    /// 导出数据到文件
    /// </summary>
    public async Task<(bool Success, string? Error, string? FilePath)> ExportToFileAsync(
        DatabaseConfig dbConfig, FileGenTask task)
    {
        var (success, error, data) = await ExecuteQueryAsync(dbConfig, task.SqlText);
        if (!success || data == null)
            return (false, error, null);

        try
        {
            // 生成文件名
            var fileName = task.FileNamePattern
                .Replace("{name}", task.Name)
                .Replace("{date}", DateTime.Now.ToString("yyyyMMdd_HHmmss"))
                .Replace("{db}", dbConfig.Name);

            var ext = task.Format switch
            {
                OutputFormat.CSV => ".csv",
                OutputFormat.XLSX => ".xlsx",
                OutputFormat.TXT => ".txt",
                _ => ".csv"
            };

            Directory.CreateDirectory(task.OutputDirectory);
            var filePath = Path.Combine(task.OutputDirectory, fileName + ext);

            switch (task.Format)
            {
                case OutputFormat.CSV:
                    await ExportCsvAsync(data, filePath);
                    break;
                case OutputFormat.XLSX:
                    ExportExcel(data, filePath);
                    break;
                case OutputFormat.TXT:
                    await ExportTxtAsync(data, filePath);
                    break;
            }

            return (true, null, filePath);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, null);
        }
    }

    private IDbConnection CreateConnection(DatabaseConfig config)
    {
        return config.DbType switch
        {
            DatabaseType.MySQL => new MySqlConnection(config.GetConnectionString()),
            DatabaseType.Oracle => new OracleConnection(config.GetConnectionString()),
            DatabaseType.PostgreSQL => new NpgsqlConnection(config.GetConnectionString()),
            DatabaseType.GoldenDB => new MySqlConnection(config.GetConnectionString()),
            _ => throw new NotSupportedException($"不支持的数据库类型: {config.DbType}")
        };
    }

    private async Task ExportCsvAsync(DataTable data, string filePath)
    {
        using var writer = new StreamWriter(filePath, false, System.Text.Encoding.UTF8);

        // 写入表头
        var headers = data.Columns.Cast<DataColumn>().Select(c => EscapeCsv(c.ColumnName));
        await writer.WriteLineAsync(string.Join(",", headers));

        // 写入数据
        foreach (DataRow row in data.Rows)
        {
            var values = row.ItemArray.Select(v => EscapeCsv(v?.ToString() ?? ""));
            await writer.WriteLineAsync(string.Join(",", values));
        }
    }

    private void ExportExcel(DataTable data, string filePath)
    {
        using var workbook = new ClosedXML.Excel.XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Sheet1");
        worksheet.Cell(1, 1).InsertTable(data);
        worksheet.Columns().AdjustToContents();
        workbook.SaveAs(filePath);
    }

    private async Task ExportTxtAsync(DataTable data, string filePath)
    {
        using var writer = new StreamWriter(filePath, false, System.Text.Encoding.UTF8);

        // 写入表头
        await writer.WriteLineAsync(string.Join("\t", data.Columns.Cast<DataColumn>().Select(c => c.ColumnName)));

        // 写入数据
        foreach (DataRow row in data.Rows)
        {
            await writer.WriteLineAsync(string.Join("\t", row.ItemArray.Select(v => v?.ToString() ?? "")));
        }
    }

    private string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
