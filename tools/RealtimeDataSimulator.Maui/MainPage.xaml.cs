using System.Collections.ObjectModel;
using System.Data;
using RealtimeDataSimulator.Maui.Services;

namespace RealtimeDataSimulator.Maui;

public partial class MainPage : ContentPage
{
    private SqlTableLoader? _db;
    private RealtimeDataGenerator? _generator;
    private IDispatcherTimer? _streamTimer;
    private bool _isStreaming;
    private bool _isInitialized;
    private string _currentTable = "inventory";

    private readonly ObservableCollection<string> _rows = new();
    private readonly ObservableCollection<string> _log = new();

    // 탭 키 -> 조회 SQL. WPF판과 동일한 11개 테이블.
    private static readonly Dictionary<string, string> TableQueries = new()
    {
        ["inventory"] = "SELECT * FROM inventory",
        ["orders"] = "SELECT TOP 200 * FROM orders ORDER BY order_id DESC",
        ["return_request"] = "SELECT TOP 200 * FROM return_request ORDER BY return_id DESC",
        ["order_item"] = "SELECT TOP 200 * FROM order_item ORDER BY order_item_id DESC",
        ["inventory_ledger"] = "SELECT TOP 200 * FROM inventory_ledger ORDER BY ledger_id DESC",
        ["customer"] = "SELECT * FROM customer",
        ["sku"] = "SELECT * FROM sku",
        ["product"] = "SELECT * FROM product",
        ["channel"] = "SELECT * FROM channel",
        ["store"] = "SELECT * FROM store",
        ["factory"] = "SELECT * FROM factory",
    };

    public MainPage()
    {
        InitializeComponent();
        CvRows.ItemsSource = _rows;
        CvLog.ItemsSource = _log;
    }

    private void OnInitClicked(object? sender, EventArgs e)
    {
        try
        {
            LblStatus.Text = "상태: 초기화 중...";
            var connectionString = AppSettingsLoader.GetConnectionString();
            _db = new SqlTableLoader(connectionString);

            if (!_db.TestConnection(out var message))
            {
                LblStatus.Text = "상태: 연결 실패";
                Log($"[오류] {message}");
                return;
            }

            _generator = new RealtimeDataGenerator(_db);
            _generator.LoadReferenceData();
            _isInitialized = true;

            RefreshCurrentTable();
            LblStatus.Text = "상태: 대기 중 (초기화 완료)";
            Log($"[초기화] 연결 성공 — {message}. 참조 데이터 {_generator.ReferenceRowCount}행 로드됨.");
        }
        catch (Exception ex)
        {
            LblStatus.Text = "상태: 오류";
            Log($"[오류] 초기화 실패 — {ex.Message}");
        }
    }

    private void OnOneEventClicked(object? sender, EventArgs e)
    {
        if (!EnsureInitialized()) return;
        RunOneTick();
    }

    private void OnStreamClicked(object? sender, EventArgs e)
    {
        if (!EnsureInitialized()) return;

        if (_isStreaming)
        {
            _streamTimer?.Stop();
            _isStreaming = false;
            BtnStream.Text = "▶ 실시간 스트리밍 (3초 간격)";
            LblStatus.Text = "상태: 대기 중";
            Log("[스트리밍] 정지됨");
            return;
        }

        _streamTimer ??= Dispatcher.CreateTimer();
        _streamTimer.Interval = TimeSpan.FromSeconds(3);
        _streamTimer.Tick -= OnStreamTick;
        _streamTimer.Tick += OnStreamTick;
        _streamTimer.Start();

        _isStreaming = true;
        BtnStream.Text = "■ 스트리밍 정지";
        LblStatus.Text = "상태: 스트리밍 중 (3초 간격)";
        Log("[스트리밍] 시작됨 (3초 간격)");
    }

    private void OnStreamTick(object? sender, EventArgs e) => RunOneTick();

    private void OnTableTabClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not string tableKey) return;
        _currentTable = tableKey;
        RefreshCurrentTable();
    }

    private bool EnsureInitialized()
    {
        if (_isInitialized && _generator != null) return true;
        Log("[안내] 먼저 '실시간 데이터 초기화' 버튼을 눌러 DB에 연결하세요.");
        return false;
    }

    private void RunOneTick()
    {
        if (_generator == null) return;
        var result = _generator.GenerateOneEvent();
        Log(result);
        RefreshCurrentTable();
    }

    private void RefreshCurrentTable()
    {
        if (_db == null || !TableQueries.TryGetValue(_currentTable, out var sql)) return;

        try
        {
            var table = _db.Load(sql);
            var (header, rows) = FormatTable(table);

            LblTableHeader.Text = header;
            _rows.Clear();
            foreach (var row in rows) _rows.Add(row);
        }
        catch (Exception ex)
        {
            LblTableHeader.Text = $"[조회 실패: {_currentTable}]";
            Log($"[오류] {_currentTable} 조회 실패 — {ex.Message}");
        }
    }

    private void Log(string message)
    {
        _log.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {message}");
        while (_log.Count > 300) _log.RemoveAt(_log.Count - 1);
    }

    // DataTable을 고정폭 텍스트 표로 바꾼다 (MAUI엔 기본 DataGrid가 없어서
    // CollectionView에 한 줄짜리 모노스페이스 문자열을 넣는 방식으로 표를 흉내낸다).
    private static (string Header, List<string> Rows) FormatTable(DataTable table)
    {
        var columns = table.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToArray();
        var widths = columns.Select(c => Math.Min(c.Length, 20)).ToArray();

        var cellRows = new List<string[]>();
        foreach (DataRow row in table.Rows)
        {
            var cells = columns.Select(c => Truncate(Convert.ToString(row[c]) ?? "", 20)).ToArray();
            for (var i = 0; i < cells.Length; i++)
                widths[i] = Math.Max(widths[i], cells[i].Length);
            cellRows.Add(cells);
        }

        string FormatRow(string[] cells) =>
            string.Join("  ", cells.Select((c, i) => c.PadRight(widths[i])));

        var header = FormatRow(columns.Select(c => Truncate(c, 20)).ToArray());
        var rows = cellRows.Select(FormatRow).ToList();
        return (header, rows);
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];
}
