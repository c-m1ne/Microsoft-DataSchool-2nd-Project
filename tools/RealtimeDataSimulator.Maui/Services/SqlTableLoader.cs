using System.Data;
using Microsoft.Data.SqlClient;

namespace RealtimeDataSimulator.Maui.Services;

// Azure SQL(nqnqdb)에 대한 아주 얇은 접근 계층.
// EF Core를 쓰지 않고 순수 ADO.NET(SqlClient)만 쓰는 이유:
// 이 도구는 스키마를 소유하지 않는 "읽기/쓰기 둘 다 하는 외부 클라이언트"이고,
// 테이블마다 별도 엔티티 클래스를 만들기보다 DataTable로 그때그때 조회해서
// DataGrid에 그대로 바인딩하는 편이 이런 모니터링 도구에는 더 간단하다.
public class SqlTableLoader
{
    private readonly string _connectionString;

    public SqlTableLoader(string connectionString)
    {
        _connectionString = connectionString;
    }

    public DataTable Load(string sql)
    {
        var table = new DataTable();
        using var conn = new SqlConnection(_connectionString);
        using var adapter = new SqlDataAdapter(sql, conn);
        adapter.Fill(table);
        return table;
    }

    public int ExecuteScalarInt(string sql, Dictionary<string, object?> parameters)
    {
        using var conn = new SqlConnection(_connectionString);
        conn.Open();
        using var cmd = new SqlCommand(sql, conn);
        foreach (var (key, value) in parameters)
            cmd.Parameters.AddWithValue(key, value ?? DBNull.Value);

        var result = cmd.ExecuteScalar();
        return Convert.ToInt32(result);
    }

    public void Execute(string sql, Dictionary<string, object?> parameters)
    {
        using var conn = new SqlConnection(_connectionString);
        conn.Open();
        using var cmd = new SqlCommand(sql, conn);
        foreach (var (key, value) in parameters)
            cmd.Parameters.AddWithValue(key, value ?? DBNull.Value);

        cmd.ExecuteNonQuery();
    }

    public bool TestConnection(out string message)
    {
        try
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            message = $"연결 성공 (서버: {conn.DataSource}, DB: {conn.Database})";
            return true;
        }
        catch (Exception ex)
        {
            message = $"연결 실패: {ex.Message}";
            return false;
        }
    }
}
