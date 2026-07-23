using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Talk2DB.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryMasterAndTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_CategoryId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Products");

            // Hand-edited: the scaffolder read this as a rename of CategoryId, which would have
            // carried category ids straight into the new foreign key. The column is dropped and
            // a fresh one added instead, then populated by name against Inventory below.
            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "Products");

            migrationBuilder.AddColumn<int>(
                name: "InventoryId",
                table: "Products",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Inventory",
                columns: table => new
                {
                    InventoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Department = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    UPC = table.Column<int>(type: "int", nullable: false),
                    QuantityOnHand = table.Column<int>(type: "int", nullable: false),
                    Size = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Sell1For = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Promotion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PromotionDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inventory", x => x.InventoryId);
                });

            migrationBuilder.CreateTable(
                name: "InventoryTransactions",
                columns: table => new
                {
                    TransactionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InventoryId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: true),
                    Store = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StoreId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    OccurredUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryTransactions", x => x.TransactionId);
                    table.ForeignKey(
                        name: "FK_InventoryTransactions_Inventory_InventoryId",
                        column: x => x.InventoryId,
                        principalTable: "Inventory",
                        principalColumn: "InventoryId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InventoryTransactions_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "ProductId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "Inventory",
                columns: new[] { "InventoryId", "Department", "DepartmentId", "Description", "Name", "Promotion", "PromotionDescription", "QuantityOnHand", "Sell1For", "Size", "UPC" },
                values: new object[,]
                {
                    { 1, "Fresh", 20, "Pasteurized whole milk, one gallon jug.", "Whole Milk 1 Gal", "", "", 480, 4.29m, 128m, 419000741 },
                    { 2, "Fresh", 20, "Aged sharp cheddar cheese, 8 oz block.", "Sharp Cheddar Block", "BOGO", "Buy one, get one free through the weekend.", 260, 5.49m, 8m, 419000742 },
                    { 3, "Fresh", 20, "Nonfat plain Greek yogurt, 32 oz tub.", "Greek Yogurt Plain", "", "", 310, 6.19m, 32m, 419000743 },
                    { 4, "Fresh", 20, "Grade AA salted butter, four sticks.", "Salted Butter Sticks", "", "", 180, 4.99m, 16m, 419000744 },
                    { 5, "Fresh", 20, "Hand shaped sourdough loaf baked in store.", "Sourdough Boule", "", "", 90, 5.99m, 24m, 722500115 },
                    { 6, "Grocery", 10, "Sliced 100% whole wheat sandwich bread.", "Whole Wheat Bread", "2 for $6", "Two loaves for six dollars.", 240, 3.49m, 20m, 722500116 },
                    { 7, "Fresh", 20, "Bakery blueberry muffins, four pack.", "Blueberry Muffins 4ct", "", "", 70, 4.79m, 16m, 722500117 },
                    { 8, "Fresh", 20, "All butter croissants, six per pack.", "Butter Croissants 6ct", "", "", 55, 6.49m, 12m, 722500118 },
                    { 9, "Fresh", 20, "Not from concentrate orange juice, 52 oz.", "Orange Juice No Pulp", "", "", 350, 4.99m, 52m, 250000451 },
                    { 10, "Packaged", 30, "Ready to drink cold brew, black, 32 oz.", "Cold Brew Coffee", "Save $2", "Two dollars off with store card.", 200, 7.99m, 32m, 250000452 },
                    { 11, "Packaged", 30, "Unsweetened lime sparkling water, twelve cans.", "Sparkling Water 12pk", "", "", 520, 5.99m, 144m, 250000453 },
                    { 12, "Grocery", 10, "Single origin green tea, forty bags.", "Green Tea Bags 40ct", "", "", 260, 4.29m, 3m, 250000454 },
                    { 13, "Fresh", 20, "Loose yellow bananas, sold by the pound.", "Bananas", "", "", 900, 0.69m, 1m, 400001111 },
                    { 14, "Fresh", 20, "Honeycrisp apples, sold by the pound.", "Honeycrisp Apples", "Save $1/lb", "One dollar off per pound this week.", 640, 2.49m, 1m, 400001112 },
                    { 15, "Fresh", 20, "Triple washed baby spinach clamshell.", "Baby Spinach 5oz", "", "", 150, 3.99m, 5m, 400001113 },
                    { 16, "Fresh", 20, "Vine ripened roma tomatoes, by the pound.", "Roma Tomatoes", "", "", 500, 1.89m, 1m, 400001114 },
                    { 17, "Packaged", 30, "Kettle cooked potato chips with sea salt.", "Kettle Chips Sea Salt", "2 for $7", "Two bags for seven dollars.", 420, 4.49m, 8m, 284000641 },
                    { 18, "Packaged", 30, "Dry roasted almonds, lightly salted.", "Roasted Almonds 16oz", "", "", 230, 9.99m, 16m, 284000642 },
                    { 19, "Packaged", 30, "Single origin dark chocolate bar, 70% cacao.", "Dark Chocolate 70%", "", "", 300, 3.29m, 3m, 284000643 },
                    { 20, "Packaged", 30, "Classic salted pretzel twists, family size.", "Pretzel Twists", "", "", 190, 3.79m, 16m, 284000644 }
                });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 2,
                column: "InventoryId",
                value: 2);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 3,
                column: "InventoryId",
                value: 3);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 4,
                column: "InventoryId",
                value: 4);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 5,
                column: "InventoryId",
                value: 5);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 6,
                column: "InventoryId",
                value: 6);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 7,
                column: "InventoryId",
                value: 7);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 8,
                column: "InventoryId",
                value: 8);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 9,
                column: "InventoryId",
                value: 9);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 10,
                column: "InventoryId",
                value: 10);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 11,
                column: "InventoryId",
                value: 11);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 12,
                column: "InventoryId",
                value: 12);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 13,
                column: "InventoryId",
                value: 13);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 14,
                column: "InventoryId",
                value: 14);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 15,
                column: "InventoryId",
                value: 15);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 16,
                column: "InventoryId",
                value: 16);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 17,
                column: "InventoryId",
                value: 17);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 18,
                column: "InventoryId",
                value: 18);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 19,
                column: "InventoryId",
                value: 19);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 20,
                column: "InventoryId",
                value: 20);

            // Hand-added: link every remaining product row to a master before the foreign key
            // and the unique index go on. The seed updates above cover the seeded rows; these
            // two statements cover anything else the database picked up along the way.
            migrationBuilder.Sql("""
                UPDATE p
                   SET p.InventoryId = i.InventoryId
                  FROM Products AS p
                  JOIN Inventory AS i ON i.Name = p.Name
                 WHERE p.InventoryId = 0;
                """);

            // Products with no matching master get one of their own. It opens at zero on hand:
            // the units those rows hold are already sitting at the store, not in the warehouse,
            // so counting them again here would invent stock.
            migrationBuilder.Sql("""
                INSERT INTO Inventory
                    (Name, Description, Department, DepartmentId, UPC, QuantityOnHand,
                     Size, Sell1For, Promotion, PromotionDescription)
                SELECT p.Name, p.Description, p.Department, p.DepartmentId, p.UPC, 0,
                       p.Size, p.Sell1For, p.Promotion, p.PromotionDescription
                  FROM (SELECT Name, Description, Department, DepartmentId, UPC,
                               Size, Sell1For, Promotion, PromotionDescription,
                               ROW_NUMBER() OVER (PARTITION BY Name ORDER BY ProductId) AS rn
                          FROM Products WHERE InventoryId = 0) AS p
                 WHERE p.rn = 1;

                UPDATE p
                   SET p.InventoryId = i.InventoryId
                  FROM Products AS p
                  JOIN Inventory AS i ON i.Name = p.Name
                 WHERE p.InventoryId = 0;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Products_InventoryId_StoreId",
                table: "Products",
                columns: new[] { "InventoryId", "StoreId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Inventory_Name",
                table: "Inventory",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_InventoryId",
                table: "InventoryTransactions",
                column: "InventoryId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_OccurredUtc",
                table: "InventoryTransactions",
                column: "OccurredUtc");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_ProductId",
                table: "InventoryTransactions",
                column: "ProductId");

            migrationBuilder.AddForeignKey(
                name: "FK_Products_Inventory_InventoryId",
                table: "Products",
                column: "InventoryId",
                principalTable: "Inventory",
                principalColumn: "InventoryId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Products_Inventory_InventoryId",
                table: "Products");

            migrationBuilder.DropTable(
                name: "InventoryTransactions");

            migrationBuilder.DropTable(
                name: "Inventory");

            migrationBuilder.DropIndex(
                name: "IX_Products_InventoryId_StoreId",
                table: "Products");

            // Mirrors the hand-edited Up: the column was added, not renamed, so it is dropped
            // and CategoryId comes back empty. Category values are not recoverable.
            migrationBuilder.DropColumn(
                name: "InventoryId",
                table: "Products");

            migrationBuilder.AddColumn<int>(
                name: "CategoryId",
                table: "Products",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Products",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 1,
                column: "Category",
                value: "Dairy");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 2,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Dairy", 1 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 3,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Dairy", 1 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 4,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Dairy", 1 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 5,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Bakery", 2 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 6,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Bakery", 2 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 7,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Bakery", 2 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 8,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Bakery", 2 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 9,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Beverages", 3 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 10,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Beverages", 3 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 11,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Beverages", 3 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 12,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Beverages", 3 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 13,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Produce", 4 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 14,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Produce", 4 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 15,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Produce", 4 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 16,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Produce", 4 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 17,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Snacks", 5 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 18,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Snacks", 5 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 19,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Snacks", 5 });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "ProductId",
                keyValue: 20,
                columns: new[] { "Category", "CategoryId" },
                values: new object[] { "Snacks", 5 });

            migrationBuilder.CreateIndex(
                name: "IX_Products_CategoryId",
                table: "Products",
                column: "CategoryId");
        }
    }
}
