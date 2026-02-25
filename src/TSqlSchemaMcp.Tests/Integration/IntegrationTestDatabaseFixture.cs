using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using TSqlSchemaMcp.Services;
using Xunit;

namespace TSqlSchemaMcp.Tests.Integration;

public class IntegrationTestDatabaseFixture : IAsyncLifetime
{
    private const string TestDatabaseName = "TSqlSchemaMcp_IntegrationTest";

    internal const string MasterConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True";

    private static readonly string TestDbConnectionString =
        $"Server=(localdb)\\MSSQLLocalDB;Database={TestDatabaseName};Trusted_Connection=True;TrustServerCertificate=True";

    public DatabaseConnectionFactory? DbFactory { get; private set; }

    public async Task InitializeAsync()
    {
        // LocalDB が利用できない場合はスキップ（IntegrationFactAttribute 側でも制御）
        if (!TryConnectLocalDb())
        {
            return;
        }

        // テスト用 DB を作成（既存の場合は再作成）
        await RecreateDatabaseAsync();

        DbFactory = new DatabaseConnectionFactory(TestDbConnectionString);

        using IDbConnection connection = DbFactory.CreateConnection();

        // セットアップをバッチごとに実行
        foreach (string batch in SetupBatches)
        {
            await connection.ExecuteAsync(batch);
        }
    }

    public async Task DisposeAsync()
    {
        if (DbFactory is null)
        {
            return;
        }

        // テスト用 DB を削除
        await DropDatabaseAsync();
    }

    private static bool TryConnectLocalDb()
    {
        try
        {
            using var connection = new SqlConnection(MasterConnectionString);
            connection.Open();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static async Task RecreateDatabaseAsync()
    {
        using var connection = new SqlConnection(MasterConnectionString);
        await connection.OpenAsync();

        // 既存の接続を切断して DB を削除
        await connection.ExecuteAsync($"""
            IF DB_ID('{TestDatabaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{TestDatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{TestDatabaseName}];
            END
            """);

        await connection.ExecuteAsync($"CREATE DATABASE [{TestDatabaseName}]");
    }

    private static async Task DropDatabaseAsync()
    {
        using var connection = new SqlConnection(MasterConnectionString);
        await connection.OpenAsync();

        await connection.ExecuteAsync($"""
            IF DB_ID('{TestDatabaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{TestDatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{TestDatabaseName}];
            END
            """);
    }

    private static readonly string[] SetupBatches =
    [
        // 1. スキーマ作成
        """
        IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'test_schema')
            EXEC('CREATE SCHEMA test_schema');
        """,

        // 2. 親テーブル（PK, Identity, Default, Computed Column）
        """
        CREATE TABLE test_schema.__mcp_test_Products (
            ProductId       int           IDENTITY(1,1) NOT NULL,
            ProductName     nvarchar(200) NOT NULL,
            Price           decimal(10,2) NOT NULL CONSTRAINT DF___mcp_test_Products_Price DEFAULT (0.00),
            TaxRate         decimal(5,4)  NOT NULL CONSTRAINT DF___mcp_test_Products_TaxRate DEFAULT (0.10),
            PriceWithTax    AS (Price * (1 + TaxRate)),
            IsActive        bit           NOT NULL CONSTRAINT DF___mcp_test_Products_IsActive DEFAULT (1),
            CreatedAt       datetime2(7)  NOT NULL CONSTRAINT DF___mcp_test_Products_CreatedAt DEFAULT (SYSDATETIME()),
            CONSTRAINT PK___mcp_test_Products PRIMARY KEY CLUSTERED (ProductId)
        );
        """,

        // 3. 拡張プロパティ（テーブル）
        """
        EXEC sp_addextendedproperty
            @name = N'MS_Description',
            @value = N'Integration test product master table',
            @level0type = N'SCHEMA', @level0name = N'test_schema',
            @level1type = N'TABLE',  @level1name = N'__mcp_test_Products';
        """,

        // 4. 拡張プロパティ（カラム: ProductId）
        """
        EXEC sp_addextendedproperty
            @name = N'MS_Description',
            @value = N'Auto-incrementing product identifier',
            @level0type = N'SCHEMA', @level0name = N'test_schema',
            @level1type = N'TABLE',  @level1name = N'__mcp_test_Products',
            @level2type = N'COLUMN', @level2name = N'ProductId';
        """,

        // 5. 子テーブル（FK で親を参照）
        """
        CREATE TABLE test_schema.__mcp_test_OrderItems (
            OrderItemId     int           IDENTITY(1,1) NOT NULL,
            ProductId       int           NOT NULL,
            Quantity        int           NOT NULL CONSTRAINT DF___mcp_test_OrderItems_Qty DEFAULT (1),
            UnitPrice       decimal(10,2) NOT NULL,
            OrderDate       datetime2(7)  NOT NULL CONSTRAINT DF___mcp_test_OrderItems_OrderDate DEFAULT (SYSDATETIME()),
            CONSTRAINT PK___mcp_test_OrderItems PRIMARY KEY CLUSTERED (OrderItemId),
            CONSTRAINT FK___mcp_test_OrderItems_Products
                FOREIGN KEY (ProductId) REFERENCES test_schema.__mcp_test_Products(ProductId)
                ON DELETE CASCADE
                ON UPDATE NO ACTION
        );
        """,

        // 6. ビュー
        """
        CREATE VIEW test_schema.__mcp_test_ActiveProducts AS
            SELECT ProductId, ProductName, Price, PriceWithTax
            FROM test_schema.__mcp_test_Products
            WHERE IsActive = 1;
        """,

        // 7. ユニークインデックス
        """
        CREATE UNIQUE NONCLUSTERED INDEX UQ___mcp_test_Products_ProductName
            ON test_schema.__mcp_test_Products (ProductName);
        """,

        // 8. フィルタ付きインデックス（INCLUDE 列あり）
        """
        CREATE NONCLUSTERED INDEX IX___mcp_test_OrderItems_ProductId_Active
            ON test_schema.__mcp_test_OrderItems (ProductId)
            INCLUDE (Quantity, UnitPrice)
            WHERE OrderDate >= '2024-01-01';
        """,

        // 9. ストアドプロシージャ（出力パラメータ付き）
        """
        CREATE PROCEDURE test_schema.__mcp_test_GetProductSummary
            @ProductId int,
            @TotalOrders int OUTPUT,
            @TotalQuantity int OUTPUT
        AS
        BEGIN
            SET NOCOUNT ON;
            SELECT
                @TotalOrders = COUNT(*),
                @TotalQuantity = ISNULL(SUM(Quantity), 0)
            FROM test_schema.__mcp_test_OrderItems
            WHERE ProductId = @ProductId;
        END;
        """,

        // 10. スカラー関数
        """
        CREATE FUNCTION test_schema.__mcp_test_CalculateTotal(
            @Quantity int,
            @UnitPrice decimal(10,2)
        )
        RETURNS decimal(18,2)
        AS
        BEGIN
            RETURN @Quantity * @UnitPrice;
        END;
        """,

        // 11. インラインテーブル値関数
        """
        CREATE FUNCTION test_schema.__mcp_test_GetOrdersByProduct(
            @ProductId int
        )
        RETURNS TABLE
        AS
        RETURN
        (
            SELECT OrderItemId, Quantity, UnitPrice, OrderDate
            FROM test_schema.__mcp_test_OrderItems
            WHERE ProductId = @ProductId
        );
        """,

        // 12. テストデータ投入
        """
        INSERT INTO test_schema.__mcp_test_Products (ProductName, Price, TaxRate)
        VALUES
            (N'Widget', 10.00, 0.10),
            (N'Gadget', 25.50, 0.08),
            (N'Doohickey', 5.75, 0.10);
        """
    ];
}
