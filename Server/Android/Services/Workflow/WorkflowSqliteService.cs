using H2.Server.Android.Database;
using H2.Server.Android.Models.Workflow;
using H2.Server.Android.Requests.Workflow;
using System.Data.SQLite;
using System.Text.Json;

namespace H2.Server.Android.Services.Workflow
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
                        folder_id,
                        sort_order,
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
                        folder_id,
                        sort_order,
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

                string folderId = request.FolderId?.Trim() ?? existed?.FolderId ?? string.Empty;

                using SQLiteConnection connection = SqliteProcess.GetH2PHONEDBConnection();
                connection.Open();

                if (folderId.Length > 0 && !FolderExists(connection, folderId))
                    throw new ArgumentException("Không tìm thấy thư mục luồng chạy");

                if (existed == null)
                {
                    string insertSql = @"
                        INSERT INTO workflow (
                            id,
                            name,
                            folder_id,
                            sort_order,
                            nodes_json,
                            edges_json,
                            created_at,
                            updated_at
                        )
                        VALUES (
                            @id,
                            @name,
                            @folder_id,
                            (SELECT COALESCE(MAX(sort_order), 0) + 1 FROM workflow WHERE folder_id = @folder_id),
                            @nodes_json,
                            @edges_json,
                            @created_at,
                            @updated_at
                        )
                    ";

                    using SQLiteCommand command = new SQLiteCommand(insertSql, connection);
                    command.Parameters.AddWithValue("@id", workflowId);
                    command.Parameters.AddWithValue("@name", request.Name.Trim());
                    command.Parameters.AddWithValue("@folder_id", folderId);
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
                            folder_id = @folder_id,
                            nodes_json = @nodes_json,
                            edges_json = @edges_json,
                            updated_at = @updated_at
                        WHERE id = @id
                    ";

                    using SQLiteCommand command = new SQLiteCommand(updateSql, connection);
                    command.Parameters.AddWithValue("@id", workflowId);
                    command.Parameters.AddWithValue("@name", request.Name.Trim());
                    command.Parameters.AddWithValue("@folder_id", folderId);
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

        public async Task<List<WorkflowFolderItem>> GetFoldersAsync()
        {
            await _lock.WaitAsync();
            try
            {
                using SQLiteConnection connection = SqliteProcess.GetH2PHONEDBConnection();
                connection.Open();
                using SQLiteCommand command = new(
                    "SELECT id, name, sort_order FROM workflow_folder ORDER BY sort_order, name", connection);
                using SQLiteDataReader reader = command.ExecuteReader();
                List<WorkflowFolderItem> folders = new();
                while (reader.Read())
                    folders.Add(new WorkflowFolderItem
                    {
                        Id = reader["id"].ToString() ?? "",
                        Name = reader["name"].ToString() ?? "",
                        SortOrder = Convert.ToInt32(reader["sort_order"])
                    });
                return folders;
            }
            finally { _lock.Release(); }
        }

        public async Task<WorkflowFolderItem> CreateFolderAsync(string name)
        {
            string normalizedName = name?.Trim() ?? string.Empty;
            if (normalizedName.Length == 0) throw new ArgumentException("Tên thư mục không được để trống");
            if (normalizedName.Equals("Chưa xếp", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Tên Chưa xếp đã được dùng cho luồng ngoài thư mục");
            await _lock.WaitAsync();
            try
            {
                using SQLiteConnection connection = SqliteProcess.GetH2PHONEDBConnection();
                connection.Open();
                string id = Guid.NewGuid().ToString("N");
                using SQLiteCommand command = new(
                    "INSERT INTO workflow_folder (id, name, sort_order) VALUES (@id, @name, " +
                    "(SELECT COALESCE(MAX(sort_order), 0) + 1 FROM workflow_folder))", connection);
                command.Parameters.AddWithValue("@id", id);
                command.Parameters.AddWithValue("@name", normalizedName);
                try { command.ExecuteNonQuery(); }
                catch (SQLiteException) { throw new ArgumentException("Tên thư mục đã tồn tại"); }
                using SQLiteCommand orderCommand = new("SELECT sort_order FROM workflow_folder WHERE id = @id", connection);
                orderCommand.Parameters.AddWithValue("@id", id);
                return new WorkflowFolderItem
                {
                    Id = id,
                    Name = normalizedName,
                    SortOrder = Convert.ToInt32(orderCommand.ExecuteScalar())
                };
            }
            finally { _lock.Release(); }
        }

        public async Task<bool> RenameFolderAsync(string id, string name)
        {
            string normalizedName = name?.Trim() ?? string.Empty;
            if (normalizedName.Length == 0) throw new ArgumentException("Tên thư mục không được để trống");
            if (normalizedName.Equals("Chưa xếp", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Tên Chưa xếp đã được dùng cho luồng ngoài thư mục");
            await _lock.WaitAsync();
            try
            {
                using SQLiteConnection connection = SqliteProcess.GetH2PHONEDBConnection();
                connection.Open();
                using SQLiteCommand command = new(
                    "UPDATE workflow_folder SET name = @name WHERE id = @id", connection);
                command.Parameters.AddWithValue("@id", id);
                command.Parameters.AddWithValue("@name", normalizedName);
                try { return command.ExecuteNonQuery() > 0; }
                catch (SQLiteException) { throw new ArgumentException("Tên thư mục đã tồn tại"); }
            }
            finally { _lock.Release(); }
        }

        public async Task<bool> DeleteFolderAsync(string id)
        {
            if (id == "") throw new ArgumentException("Không thể xóa thư mục Chưa xếp");
            await _lock.WaitAsync();
            try
            {
                using SQLiteConnection connection = SqliteProcess.GetH2PHONEDBConnection();
                connection.Open();
                using SQLiteTransaction transaction = connection.BeginTransaction();
                using SQLiteCommand move = new(
                    "UPDATE workflow SET folder_id = '' WHERE folder_id = @id", connection, transaction);
                move.Parameters.AddWithValue("@id", id);
                move.ExecuteNonQuery();
                using SQLiteCommand delete = new(
                    "DELETE FROM workflow_folder WHERE id = @id", connection, transaction);
                delete.Parameters.AddWithValue("@id", id);
                bool deleted = delete.ExecuteNonQuery() > 0;
                transaction.Commit();
                return deleted;
            }
            finally { _lock.Release(); }
        }

        public async Task<bool> MoveWorkflowAsync(string workflowId, string folderId)
        {
            if (string.IsNullOrWhiteSpace(workflowId))
                throw new ArgumentException("Thiếu luồng cần chuyển");
            await _lock.WaitAsync();
            try
            {
                using SQLiteConnection connection = SqliteProcess.GetH2PHONEDBConnection();
                connection.Open();
                if (!string.IsNullOrWhiteSpace(folderId) && !FolderExists(connection, folderId))
                    throw new ArgumentException("Không tìm thấy thư mục luồng chạy");
                using SQLiteCommand command = new(
                    "UPDATE workflow SET folder_id = @folder_id, sort_order = " +
                    "(SELECT COALESCE(MAX(sort_order), 0) + 1 FROM workflow WHERE folder_id = @folder_id) WHERE id = @id", connection);
                command.Parameters.AddWithValue("@folder_id", folderId);
                command.Parameters.AddWithValue("@id", workflowId);
                return command.ExecuteNonQuery() > 0;
            }
            finally { _lock.Release(); }
        }

        public async Task ReorderFoldersAsync(List<string> folderIds)
        {
            await _lock.WaitAsync();
            try
            {
                using SQLiteConnection connection = SqliteProcess.GetH2PHONEDBConnection();
                connection.Open();
                using SQLiteTransaction transaction = connection.BeginTransaction();
                List<string> existing = new();
                using (SQLiteCommand read = new("SELECT id FROM workflow_folder", connection, transaction))
                using (SQLiteDataReader reader = read.ExecuteReader())
                    while (reader.Read()) existing.Add(reader.GetString(0));
                if (folderIds == null || folderIds.Count != existing.Count ||
                    !folderIds.ToHashSet().SetEquals(existing) || folderIds.Count != folderIds.Distinct().Count())
                    throw new ArgumentException("Danh sách thư mục không hợp lệ");
                using SQLiteCommand update = new("UPDATE workflow_folder SET sort_order = @sort_order WHERE id = @id", connection, transaction);
                for (int index = 0; index < folderIds.Count; index++)
                {
                    update.Parameters.Clear();
                    update.Parameters.AddWithValue("@sort_order", index);
                    update.Parameters.AddWithValue("@id", folderIds[index]);
                    update.ExecuteNonQuery();
                }
                transaction.Commit();
            }
            finally { _lock.Release(); }
        }

        public async Task ReorderWorkflowsAsync(string folderId, List<string> workflowIds)
        {
            folderId ??= string.Empty;
            await _lock.WaitAsync();
            try
            {
                using SQLiteConnection connection = SqliteProcess.GetH2PHONEDBConnection();
                connection.Open();
                if (folderId.Length > 0 && !FolderExists(connection, folderId))
                    throw new ArgumentException("Không tìm thấy thư mục luồng chạy");
                using SQLiteTransaction transaction = connection.BeginTransaction();
                List<string> existing = new();
                using (SQLiteCommand read = new("SELECT id FROM workflow WHERE folder_id = @folder_id", connection, transaction))
                {
                    read.Parameters.AddWithValue("@folder_id", folderId);
                    using SQLiteDataReader reader = read.ExecuteReader();
                    while (reader.Read()) existing.Add(reader.GetString(0));
                }
                if (workflowIds == null || workflowIds.Count != existing.Count ||
                    !workflowIds.ToHashSet().SetEquals(existing) || workflowIds.Count != workflowIds.Distinct().Count())
                    throw new ArgumentException("Danh sách luồng không hợp lệ");
                using SQLiteCommand update = new("UPDATE workflow SET sort_order = @sort_order WHERE id = @id", connection, transaction);
                for (int index = 0; index < workflowIds.Count; index++)
                {
                    update.Parameters.Clear();
                    update.Parameters.AddWithValue("@sort_order", index);
                    update.Parameters.AddWithValue("@id", workflowIds[index]);
                    update.ExecuteNonQuery();
                }
                transaction.Commit();
            }
            finally { _lock.Release(); }
        }

        private static bool FolderExists(SQLiteConnection connection, string folderId)
        {
            using SQLiteCommand command = new(
                "SELECT 1 FROM workflow_folder WHERE id = @id LIMIT 1", connection);
            command.Parameters.AddWithValue("@id", folderId);
            return command.ExecuteScalar() != null;
        }

        private WorkflowFileItem? GetByIdInternal(string id)
        {
            using SQLiteConnection connection = SqliteProcess.GetH2PHONEDBConnection();
            connection.Open();

            string sql = @"
                SELECT
                    id,
                    name,
                    folder_id,
                    sort_order,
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
                FolderId = reader["folder_id"]?.ToString() ?? string.Empty,
                SortOrder = Convert.ToInt32(reader["sort_order"]),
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
