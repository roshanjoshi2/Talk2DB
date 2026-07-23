using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Talk2DB.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreateWithSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    ProductId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Department = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    UPC = table.Column<int>(type: "int", nullable: false),
                    Inventory = table.Column<int>(type: "int", nullable: false),
                    Size = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Sell1For = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Promotion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PromotionDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    Store = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StoreId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.ProductId);
                });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "ProductId", "Category", "CategoryId", "Department", "DepartmentId", "Description", "Inventory", "Name", "Promotion", "PromotionDescription", "Sell1For", "Size", "Store", "StoreId", "UPC" },
                values: new object[,]
                {
                    { 1, "Dairy", 1, "Fresh", 20, "Pasteurized whole milk, one gallon jug.", 120, "Whole Milk 1 Gal", "", "", 4.29m, 128m, "Downtown", 1, 419000741 },
                    { 2, "Dairy", 1, "Fresh", 20, "Aged sharp cheddar cheese, 8 oz block.", 64, "Sharp Cheddar Block", "BOGO", "Buy one, get one free through the weekend.", 5.49m, 8m, "Downtown", 1, 419000742 },
                    { 3, "Dairy", 1, "Fresh", 20, "Nonfat plain Greek yogurt, 32 oz tub.", 88, "Greek Yogurt Plain", "", "", 6.19m, 32m, "Riverside", 2, 419000743 },
                    { 4, "Dairy", 1, "Fresh", 20, "Grade AA salted butter, four sticks.", 45, "Salted Butter Sticks", "", "", 4.99m, 16m, "Northgate", 3, 419000744 },
                    { 5, "Bakery", 2, "Fresh", 20, "Hand shaped sourdough loaf baked in store.", 30, "Sourdough Boule", "", "", 5.99m, 24m, "Downtown", 1, 722500115 },
                    { 6, "Bakery", 2, "Grocery", 10, "Sliced 100% whole wheat sandwich bread.", 76, "Whole Wheat Bread", "2 for $6", "Two loaves for six dollars.", 3.49m, 20m, "Riverside", 2, 722500116 },
                    { 7, "Bakery", 2, "Fresh", 20, "Bakery blueberry muffins, four pack.", 22, "Blueberry Muffins 4ct", "", "", 4.79m, 16m, "Northgate", 3, 722500117 },
                    { 8, "Bakery", 2, "Fresh", 20, "All butter croissants, six per pack.", 18, "Butter Croissants 6ct", "", "", 6.49m, 12m, "Downtown", 1, 722500118 },
                    { 9, "Beverages", 3, "Fresh", 20, "Not from concentrate orange juice, 52 oz.", 95, "Orange Juice No Pulp", "", "", 4.99m, 52m, "Downtown", 1, 250000451 },
                    { 10, "Beverages", 3, "Packaged", 30, "Ready to drink cold brew, black, 32 oz.", 54, "Cold Brew Coffee", "Save $2", "Two dollars off with store card.", 7.99m, 32m, "Riverside", 2, 250000452 },
                    { 11, "Beverages", 3, "Packaged", 30, "Unsweetened lime sparkling water, twelve cans.", 140, "Sparkling Water 12pk", "", "", 5.99m, 144m, "Northgate", 3, 250000453 },
                    { 12, "Beverages", 3, "Grocery", 10, "Single origin green tea, forty bags.", 67, "Green Tea Bags 40ct", "", "", 4.29m, 3m, "Riverside", 2, 250000454 },
                    { 13, "Produce", 4, "Fresh", 20, "Loose yellow bananas, sold by the pound.", 320, "Bananas", "", "", 0.69m, 1m, "Downtown", 1, 400001111 },
                    { 14, "Produce", 4, "Fresh", 20, "Honeycrisp apples, sold by the pound.", 210, "Honeycrisp Apples", "Save $1/lb", "One dollar off per pound this week.", 2.49m, 1m, "Riverside", 2, 400001112 },
                    { 15, "Produce", 4, "Fresh", 20, "Triple washed baby spinach clamshell.", 48, "Baby Spinach 5oz", "", "", 3.99m, 5m, "Northgate", 3, 400001113 },
                    { 16, "Produce", 4, "Fresh", 20, "Vine ripened roma tomatoes, by the pound.", 175, "Roma Tomatoes", "", "", 1.89m, 1m, "Downtown", 1, 400001114 },
                    { 17, "Snacks", 5, "Packaged", 30, "Kettle cooked potato chips with sea salt.", 130, "Kettle Chips Sea Salt", "2 for $7", "Two bags for seven dollars.", 4.49m, 8m, "Riverside", 2, 284000641 },
                    { 18, "Snacks", 5, "Packaged", 30, "Dry roasted almonds, lightly salted.", 72, "Roasted Almonds 16oz", "", "", 9.99m, 16m, "Northgate", 3, 284000642 },
                    { 19, "Snacks", 5, "Packaged", 30, "Single origin dark chocolate bar, 70% cacao.", 96, "Dark Chocolate 70%", "", "", 3.29m, 3m, "Downtown", 1, 284000643 },
                    { 20, "Snacks", 5, "Packaged", 30, "Classic salted pretzel twists, family size.", 58, "Pretzel Twists", "", "", 3.79m, 16m, "Riverside", 2, 284000644 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Products_CategoryId",
                table: "Products",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_StoreId",
                table: "Products",
                column: "StoreId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Products");
        }
    }
}
