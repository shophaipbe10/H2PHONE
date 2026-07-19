using H2PHONE.Core.Database;
using H2PHONE.Core.Models.WorkFlow;
using H2PHONE.Core.Requests.WorkFlow;
using System.Data.SQLite;
using System.Text.Json;

namespace H2PHONE.Core.Services.WorkFlow
{
    public class WorkflowSqliteService
    {
        private readonly SemaphoreSlim _lock = new(1, 1);

        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = false,
            PropertyNameCaseInsensitive = true
        };

        public async Task<List<WorkflowFileItem>> GetAllAsync()
        {
            await _lock.WaitAsync();

            try
            {


                List<WorkflowFileItem> workflows = new();

                using SQLiteConnection connection = SqliteProcess.GetH2PHONEDBConnection();
                connection.Open();

                string sql = @"
                    SELECT
                        id,
                        name,
                        nodes_json,
                        edges_json,
                        created_at,
                        updated_at
                    FROM workflow
                    ORDER BY updated_at DESC
                ";

                using SQLiteCommand command = new SQLiteCommand(sql, connection);
                using SQLiteDataReader reader = command.ExecuteReader();

                while (reader.Read())
                {
                    workflows.Add(MapWorkflow(reader));
                }

                return workflows;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<WorkflowFileItem?> GetByIdAsync(string id)
        {
            await _lock.WaitAsync();

            try
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    return null;
                }



                using SQLiteConnection connection = SqliteProcess.GetH2PHONEDBConnection();
                connection.Open();

                string sql = @"
                    SELECT
                        id,
                        name,
                        nodes_json,
                        edges_json,
                        created_at,
                        updated_at
                    FROM workflow
                    WHERE id = @id
                    LIMIT 1
                ";

                using SQLiteCommand command = new SQLiteCommand(sql, connection);
                command.Parameters.AddWithValue("@id", id.Trim());

                using SQLiteDataReader reader = command.ExecuteReader();

                if (!reader.Read())
                {
                    return null;
                }

                return MapWorkflow(reader);
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<WorkflowFileItem> SaveAsync(SaveWorkflowRequest request)
        {
            await _lock.WaitAsync();

            try
            {
                if (request == null)
                {
                    throw new Exception("Dữ liệu workflow không hợp lệ");
                }

                if (string.IsNullOrWhiteSpace(request.Name))
                {
                    throw new Exception("Tên workflow không được để trống");
                }

                if (request.Nodes == null || request.Nodes.Count == 0)
                {
                    throw new Exception("Workflow chưa có node");
                }



                DateTime now = DateTime.Now;

                string workflowId = string.IsNullOrWhiteSpace(request.Id)
                    ? Guid.NewGuid().ToString("N")
                    : request.Id.Trim();

                WorkflowFileItem? existed = GetByIdInternal(workflowId);

                using SQLiteConnection connection = SqliteProcess.GetH2PHONEDBConnection();
                connection.Open();

                if (existed == null)
                {
                    string insertSql = @"
                        INSERT INTO workflow (
                            id,
                            name,
                            nodes_json,
                            edges_json,
                            created_at,
                            updated_at
                        )
                        VALUES (
                            @id,
                            @name,
                            @nodes_json,
                            @edges_json,
                            @created_at,
                            @updated_at
                        )
                    ";

                    using SQLiteCommand command = new SQLiteCommand(insertSql, connection);
                    command.Parameters.AddWithValue("@id", workflowId);
                    command.Parameters.AddWithValue("@name", request.Name.Trim());
                    command.Parameters.AddWithValue("@nodes_json", JsonSerializer.Serialize(request.Nodes ?? new(), _jsonOptions));
                    command.Parameters.AddWithValue("@edges_json", JsonSerializer.Serialize(request.Edges ?? new(), _jsonOptions));
                    command.Parameters.AddWithValue("@created_at", now.ToString("O"));
                    command.Parameters.AddWithValue("@updated_at", now.ToString("O"));
                    command.ExecuteNonQuery();
                }
                else
                {
                    string updateSql = @"
                        UPDATE workflow
                        SET
                            name = @name,
                            nodes_json = @nodes_json,
                            edges_json = @edges_json,
                            updated_at = @updated_at
                        WHERE id = @id
                    ";

                    using SQLiteCommand command = new SQLiteCommand(updateSql, connection);
                    command.Parameters.AddWithValue("@id", workflowId);
                    command.Parameters.AddWithValue("@name", request.Name.Trim());
                    command.Parameters.AddWithValue("@nodes_json", JsonSerializer.Serialize(request.Nodes ?? new(), _jsonOptions));
                    command.Parameters.AddWithValue("@edges_json", JsonSerializer.Serialize(request.Edges ?? new(), _jsonOptions));
                    command.Parameters.AddWithValue("@updated_at", now.ToString("O"));
                    command.ExecuteNonQuery();
                }

                WorkflowFileItem? saved = GetByIdInternal(workflowId);

                if (saved == null)
                {
                    throw new Exception("Lưu workflow thất bại");
                }

                return saved;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<bool> DeleteAsync(string id)
        {
            await _lock.WaitAsync();

            try
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    return false;
                }



                using SQLiteConnection connection = SqliteProcess.GetH2PHONEDBConnection();
                connection.Open();

                string sql = @"
                    DELETE FROM workflow
                    WHERE id = @id
                ";

                using SQLiteCommand command = new SQLiteCommand(sql, connection);
                command.Parameters.AddWithValue("@id", id.Trim());

                return command.ExecuteNonQuery() > 0;
            }
            finally
            {
                _lock.Release();
            }
        }

        private WorkflowFileItem? GetByIdInternal(string id)
        {
            using SQLiteConnection connection = SqliteProcess.GetH2PHONEDBConnection();
            connection.Open();

            string sql = @"
                SELECT
                    id,
                    name,
                    nodes_json,
                    edges_json,
                    created_at,
                    updated_at
                FROM workflow
                WHERE id = @id
                LIMIT 1
            ";

            using SQLiteCommand command = new SQLiteCommand(sql, connection);
            command.Parameters.AddWithValue("@id", id.Trim());

            using SQLiteDataReader reader = command.ExecuteReader();

            if (!reader.Read())
            {
                return null;
            }

            return MapWorkflow(reader);
        }

        private WorkflowFileItem MapWorkflow(SQLiteDataReader reader)
        {
            string nodesJson = reader["nodes_json"]?.ToString() ?? "[]";
            string edgesJson = reader["edges_json"]?.ToString() ?? "[]";

            return new WorkflowFileItem
            {
                Id = reader["id"]?.ToString() ?? "",
                Name = reader["name"]?.ToString() ?? "",
                Nodes = JsonSerializer.Deserialize<List<WorkflowNodeRequest>>(nodesJson, _jsonOptions) ?? new(),
                Edges = JsonSerializer.Deserialize<List<WorkflowEdgeRequest>>(edgesJson, _jsonOptions) ?? new(),
                CreatedAt = ParseDateTime(reader["created_at"]?.ToString()),
                UpdatedAt = ParseDateTime(reader["updated_at"]?.ToString())
            };
        }

        private static DateTime ParseDateTime(string? value)
        {
            if (DateTime.TryParse(value, out DateTime result))
            {
                return result;
            }

            return DateTime.Now;
        }
    }
}