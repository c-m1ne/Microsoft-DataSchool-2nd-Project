using System.Windows;
using System.Windows.Threading;
using RealtimeDataSimulator.Services;

namespace RealtimeDataSimulator;

public partial class MainWindow : Window
{
    private SqlTableLoader? _db;
    private RealtimeDataGenerator? _generator;
    private DispatcherTimer? _streamTimer;
    private bool _isStreaming;
    private bool _isInitialized;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void BtnInit_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            TxtStatus.Text = "상태: 초기화 중...";
            var connectionString = AppSettingsLoader.GetConnectionString();
            _db = new SqlTableLoader(connectionString);

            if (!_db.TestConnection(out var message))
            {
                TxtStatus.Text = "상태: 연결 실패";
                Log($"[오류] {message}");
                return;
            }

            _generator = new RealtimeDataGenerator(_db);
            _generator.LoadReferenceData();

            ReloadAllGrids();
            _isInitialized = true;

            TxtStatus.Text = "상태: 대기 중 (초기화 완료)";
            Log($"[초기화] 연결 성공 — {message}. 참조 데이터 {_generator.ReferenceRowCount}행 로드됨.");
        }
        catch (Exception ex)
        {
            TxtStatus.Text = "상태: 오류";
            Log($"[오류] 초기화 실패 — {ex.Message}");
        }
    }

    private void BtnOneEvent_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureInitialized()) return;
        RunOneTick();
    }

    private void BtnStream_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureInitialized()) return;

        if (_isStreaming)
        {
            _streamTimer?.Stop();
            _isStreaming = false;
            BtnStream.Content = "▶ 실시간 스트리밍 (3초 간격)";
            TxtStatus.Text = "상태: 대기 중";
            Log("[스트리밍] 정지됨");
            return;
        }

        _streamTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _streamTimer.Tick -= StreamTimer_Tick;
        _streamTimer.Tick += StreamTimer_Tick;
        _streamTimer.Start();

        _isStreaming = true;
        BtnStream.Content = "■ 스트리밍 정지";
        TxtStatus.Text = "상태: 스트리밍 중 (3초 간격)";
        Log("[스트리밍] 시작됨 (3초 간격)");
    }

    private void StreamTimer_Tick(object? sender, EventArgs e) => RunOneTick();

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
        ReloadLiveGrids();
    }

    private void Log(string message)
    {
        ListLog.Items.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {message}");
        while (ListLog.Items.Count > 300) ListLog.Items.RemoveAt(ListLog.Items.Count - 1);
    }

    // 트랜잭션이 생길 때마다 값이 바뀌는 5개 탭만 다시 조회한다 (가벼운 새로고침).
    private void ReloadLiveGrids()
    {
        if (_db == null) return;
        GridInventory.ItemsSource = _db.Load("SELECT * FROM inventory").DefaultView;
        GridOrders.ItemsSource = _db.Load("SELECT TOP 200 * FROM orders ORDER BY order_id DESC").DefaultView;
        GridReturns.ItemsSource = _db.Load("SELECT TOP 200 * FROM return_request ORDER BY return_id DESC").DefaultView;
        GridOrderItems.ItemsSource = _db.Load("SELECT TOP 200 * FROM order_item ORDER BY order_item_id DESC").DefaultView;
        GridLedger.ItemsSource = _db.Load("SELECT TOP 200 * FROM inventory_ledger ORDER BY ledger_id DESC").DefaultView;
    }

    // 마스터/기준 데이터 6개 탭은 초기화 시 한 번만 불러온다 (자주 안 바뀜).
    private void ReloadMasterGrids()
    {
        if (_db == null) return;
        GridCustomer.ItemsSource = _db.Load("SELECT * FROM customer").DefaultView;
        GridSku.ItemsSource = _db.Load("SELECT * FROM sku").DefaultView;
        GridProduct.ItemsSource = _db.Load("SELECT * FROM product").DefaultView;
        GridChannel.ItemsSource = _db.Load("SELECT * FROM channel").DefaultView;
        GridStore.ItemsSource = _db.Load("SELECT * FROM store").DefaultView;
        GridFactory.ItemsSource = _db.Load("SELECT * FROM factory").DefaultView;
    }

    private void ReloadAllGrids()
    {
        ReloadLiveGrids();
        ReloadMasterGrids();
    }
}
