using FashionAiDashboard.Api.Models.Auth;
using FashionAiDashboard.Api.Models.Chat;
using FashionAiDashboard.Api.Models.Forecast;
using FashionAiDashboard.Api.Models.Lookup;
using FashionAiDashboard.Api.Models.Reorder;
using Microsoft.EntityFrameworkCore;

namespace FashionAiDashboard.Api.Data;

// 백엔드 기획서 4.1/4.2절: 기존 운영 데이터(dbo)와 앱 전용 데이터(app)를
// 같은 Azure SQL Database 안에서 스키마만 분리해 같이 쓴다.
public class FashionAiDbContext : DbContext
{
    public FashionAiDbContext(DbContextOptions<FashionAiDbContext> options) : base(options)
    {
    }

    // 기존 운영 데이터 (dbo, 읽기 전용으로만 사용)
    public DbSet<ProductRecord> Products => Set<ProductRecord>();
    public DbSet<SkuRecord> Skus => Set<SkuRecord>();
    public DbSet<InventoryRecord> Inventory => Set<InventoryRecord>();
    public DbSet<OrderRecord> Orders => Set<OrderRecord>();
    public DbSet<OrderItemRecord> OrderItems => Set<OrderItemRecord>();

    // 앱 전용 데이터 (app)
    public DbSet<ReorderRecommendationRecord> ReorderRecommendations => Set<ReorderRecommendationRecord>();
    public DbSet<ApprovalDecisionRecord> ApprovalDecisions => Set<ApprovalDecisionRecord>();
    public DbSet<ChatMessageRecord> ChatMessages => Set<ChatMessageRecord>();
    public DbSet<RegisteredUserRecord> RegisteredUsers => Set<RegisteredUserRecord>();

    // 예측대조 탭 설계서(나경) 5절 — 나경님 스크립트가 이미 만들어 놓은 테이블/뷰(읽기 전용).
    public DbSet<ForecastRunRecord> ForecastRuns => Set<ForecastRunRecord>();
    public DbSet<ForecastDailyRecord> ForecastDaily => Set<ForecastDailyRecord>();
    public DbSet<VActualDailyRow> ActualDailyView => Set<VActualDailyRow>();

    // 카테고리/SKU별 예측 참고값 뷰(나경, 2026-09-27 추가) — 예측대조 탭 카테고리 필터용.
    public DbSet<VForecastCategoryDailyRow> ForecastCategoryDaily => Set<VForecastCategoryDailyRow>();
    public DbSet<VForecastSkuDailyRow> ForecastSkuDaily => Set<VForecastSkuDailyRow>();

    // 데이터조회 탭 설계서(나경) 4.2절 — 기존 운영 데이터(dbo), 읽기 전용.
    public DbSet<ReturnRequestRow> ReturnRequests => Set<ReturnRequestRow>();
    public DbSet<ChannelRecord> Channels => Set<ChannelRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ReorderRecommendationRecord>()
            .HasMany(r => r.Decisions)
            .WithOne(d => d.ReorderRecommendation)
            .HasForeignKey(d => d.ReorderRecommendationId);

        modelBuilder.Entity<RegisteredUserRecord>()
            .HasIndex(u => u.ObjectId)
            .IsUnique();

        // 기존 운영 테이블(dbo)은 이 앱이 소유/생성하는 대상이 아니라 이미 존재하는
        // 테이블을 읽기 전용으로 참조만 하는 것이므로, EF 마이그레이션이 이 테이블들을
        // CREATE/ALTER/DROP 하지 않도록 명시적으로 제외해야 한다.
        // (이걸 빼먹어서 방금 "There is already an object named 'inventory'" 오류가 났음.)
        modelBuilder.Entity<ProductRecord>().ToTable("product", t => t.ExcludeFromMigrations());
        modelBuilder.Entity<SkuRecord>().ToTable("sku", t => t.ExcludeFromMigrations());
        modelBuilder.Entity<InventoryRecord>().ToTable("inventory", t => t.ExcludeFromMigrations());
        modelBuilder.Entity<OrderRecord>().ToTable("orders", t => t.ExcludeFromMigrations());
        modelBuilder.Entity<OrderItemRecord>().ToTable("order_item", t => t.ExcludeFromMigrations());

        // 예측 테이블/뷰도 나경님 스크립트가 이미 만든 것이므로 마이그레이션 대상에서 제외.
        modelBuilder.Entity<ForecastRunRecord>().ToTable("forecast_run", t => t.ExcludeFromMigrations());
        modelBuilder.Entity<ForecastDailyRecord>().HasKey(x => new { x.RunId, x.ForecastDate });
        modelBuilder.Entity<ForecastDailyRecord>().ToTable("forecast_daily", t => t.ExcludeFromMigrations());
        modelBuilder.Entity<VActualDailyRow>().HasNoKey().ToView("v_actual_daily");
        modelBuilder.Entity<VForecastCategoryDailyRow>().HasNoKey().ToView("v_forecast_category_daily");
        modelBuilder.Entity<VForecastSkuDailyRow>().HasNoKey().ToView("v_forecast_sku_daily");

        modelBuilder.Entity<ReturnRequestRow>().ToTable("return_request", t => t.ExcludeFromMigrations());
        modelBuilder.Entity<ChannelRecord>().ToTable("channel", t => t.ExcludeFromMigrations());
    }
}
