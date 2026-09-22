using FashionAiDashboard.Api.Models.Auth;
using FashionAiDashboard.Api.Models.Chat;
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
    }
}
