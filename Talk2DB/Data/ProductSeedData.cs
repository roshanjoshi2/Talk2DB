using Talk2DB.Models;

namespace Talk2DB.Data
{
    // Seed rows applied through a migration (see Talk2DbContext.OnModelCreating).
    // Stores:      1 Downtown, 2 Riverside, 3 Northgate
    // Departments: 10 Grocery, 20 Fresh, 30 Packaged
    //
    // Inventory holds the warehouse master row for each item; Products are the per-store
    // placements stocked from it. The seed keeps InventoryId equal to ProductId so the two
    // sets line up one to one at the start — later sends create additional product rows.
    //
    // UPCs are shortened stand-ins: UPC is an int, so a real 12 digit UPC-A does not fit.
    // Widen the property to long before loading production barcodes.
    public static class ProductSeedData
    {
        public static Inventory[] Inventories =>
        [
            new Inventory { InventoryId = 1, Name = "Whole Milk 1 Gal", Description = "Pasteurized whole milk, one gallon jug.", Department = "Fresh", DepartmentId = 20, UPC = 419000741, QuantityOnHand = 480, Size = 128m, Sell1For = 4.29m, Promotion = "", PromotionDescription = "" },
            new Inventory { InventoryId = 2, Name = "Sharp Cheddar Block", Description = "Aged sharp cheddar cheese, 8 oz block.", Department = "Fresh", DepartmentId = 20, UPC = 419000742, QuantityOnHand = 260, Size = 8m, Sell1For = 5.49m, Promotion = "BOGO", PromotionDescription = "Buy one, get one free through the weekend." },
            new Inventory { InventoryId = 3, Name = "Greek Yogurt Plain", Description = "Nonfat plain Greek yogurt, 32 oz tub.", Department = "Fresh", DepartmentId = 20, UPC = 419000743, QuantityOnHand = 310, Size = 32m, Sell1For = 6.19m, Promotion = "", PromotionDescription = "" },
            new Inventory { InventoryId = 4, Name = "Salted Butter Sticks", Description = "Grade AA salted butter, four sticks.", Department = "Fresh", DepartmentId = 20, UPC = 419000744, QuantityOnHand = 180, Size = 16m, Sell1For = 4.99m, Promotion = "", PromotionDescription = "" },

            new Inventory { InventoryId = 5, Name = "Sourdough Boule", Description = "Hand shaped sourdough loaf baked in store.", Department = "Fresh", DepartmentId = 20, UPC = 722500115, QuantityOnHand = 90, Size = 24m, Sell1For = 5.99m, Promotion = "", PromotionDescription = "" },
            new Inventory { InventoryId = 6, Name = "Whole Wheat Bread", Description = "Sliced 100% whole wheat sandwich bread.", Department = "Grocery", DepartmentId = 10, UPC = 722500116, QuantityOnHand = 240, Size = 20m, Sell1For = 3.49m, Promotion = "2 for $6", PromotionDescription = "Two loaves for six dollars." },
            new Inventory { InventoryId = 7, Name = "Blueberry Muffins 4ct", Description = "Bakery blueberry muffins, four pack.", Department = "Fresh", DepartmentId = 20, UPC = 722500117, QuantityOnHand = 70, Size = 16m, Sell1For = 4.79m, Promotion = "", PromotionDescription = "" },
            new Inventory { InventoryId = 8, Name = "Butter Croissants 6ct", Description = "All butter croissants, six per pack.", Department = "Fresh", DepartmentId = 20, UPC = 722500118, QuantityOnHand = 55, Size = 12m, Sell1For = 6.49m, Promotion = "", PromotionDescription = "" },

            new Inventory { InventoryId = 9, Name = "Orange Juice No Pulp", Description = "Not from concentrate orange juice, 52 oz.", Department = "Fresh", DepartmentId = 20, UPC = 250000451, QuantityOnHand = 350, Size = 52m, Sell1For = 4.99m, Promotion = "", PromotionDescription = "" },
            new Inventory { InventoryId = 10, Name = "Cold Brew Coffee", Description = "Ready to drink cold brew, black, 32 oz.", Department = "Packaged", DepartmentId = 30, UPC = 250000452, QuantityOnHand = 200, Size = 32m, Sell1For = 7.99m, Promotion = "Save $2", PromotionDescription = "Two dollars off with store card." },
            new Inventory { InventoryId = 11, Name = "Sparkling Water 12pk", Description = "Unsweetened lime sparkling water, twelve cans.", Department = "Packaged", DepartmentId = 30, UPC = 250000453, QuantityOnHand = 520, Size = 144m, Sell1For = 5.99m, Promotion = "", PromotionDescription = "" },
            new Inventory { InventoryId = 12, Name = "Green Tea Bags 40ct", Description = "Single origin green tea, forty bags.", Department = "Grocery", DepartmentId = 10, UPC = 250000454, QuantityOnHand = 260, Size = 3m, Sell1For = 4.29m, Promotion = "", PromotionDescription = "" },

            new Inventory { InventoryId = 13, Name = "Bananas", Description = "Loose yellow bananas, sold by the pound.", Department = "Fresh", DepartmentId = 20, UPC = 400001111, QuantityOnHand = 900, Size = 1m, Sell1For = 0.69m, Promotion = "", PromotionDescription = "" },
            new Inventory { InventoryId = 14, Name = "Honeycrisp Apples", Description = "Honeycrisp apples, sold by the pound.", Department = "Fresh", DepartmentId = 20, UPC = 400001112, QuantityOnHand = 640, Size = 1m, Sell1For = 2.49m, Promotion = "Save $1/lb", PromotionDescription = "One dollar off per pound this week." },
            new Inventory { InventoryId = 15, Name = "Baby Spinach 5oz", Description = "Triple washed baby spinach clamshell.", Department = "Fresh", DepartmentId = 20, UPC = 400001113, QuantityOnHand = 150, Size = 5m, Sell1For = 3.99m, Promotion = "", PromotionDescription = "" },
            new Inventory { InventoryId = 16, Name = "Roma Tomatoes", Description = "Vine ripened roma tomatoes, by the pound.", Department = "Fresh", DepartmentId = 20, UPC = 400001114, QuantityOnHand = 500, Size = 1m, Sell1For = 1.89m, Promotion = "", PromotionDescription = "" },

            new Inventory { InventoryId = 17, Name = "Kettle Chips Sea Salt", Description = "Kettle cooked potato chips with sea salt.", Department = "Packaged", DepartmentId = 30, UPC = 284000641, QuantityOnHand = 420, Size = 8m, Sell1For = 4.49m, Promotion = "2 for $7", PromotionDescription = "Two bags for seven dollars." },
            new Inventory { InventoryId = 18, Name = "Roasted Almonds 16oz", Description = "Dry roasted almonds, lightly salted.", Department = "Packaged", DepartmentId = 30, UPC = 284000642, QuantityOnHand = 230, Size = 16m, Sell1For = 9.99m, Promotion = "", PromotionDescription = "" },
            new Inventory { InventoryId = 19, Name = "Dark Chocolate 70%", Description = "Single origin dark chocolate bar, 70% cacao.", Department = "Packaged", DepartmentId = 30, UPC = 284000643, QuantityOnHand = 300, Size = 3m, Sell1For = 3.29m, Promotion = "", PromotionDescription = "" },
            new Inventory { InventoryId = 20, Name = "Pretzel Twists", Description = "Classic salted pretzel twists, family size.", Department = "Packaged", DepartmentId = 30, UPC = 284000644, QuantityOnHand = 190, Size = 16m, Sell1For = 3.79m, Promotion = "", PromotionDescription = "" }
        ];

        public static Product[] Products =>
        [
            new Product { ProductId = 1, InventoryId = 1, Name = "Whole Milk 1 Gal", Description = "Pasteurized whole milk, one gallon jug.", Department = "Fresh", DepartmentId = 20, UPC = 419000741, Inventory = 120, Size = 128m, Sell1For = 4.29m, Promotion = "", PromotionDescription = "", Store = "Downtown", StoreId = 1 },
            new Product { ProductId = 2, InventoryId = 2, Name = "Sharp Cheddar Block", Description = "Aged sharp cheddar cheese, 8 oz block.", Department = "Fresh", DepartmentId = 20, UPC = 419000742, Inventory = 64, Size = 8m, Sell1For = 5.49m, Promotion = "BOGO", PromotionDescription = "Buy one, get one free through the weekend.", Store = "Downtown", StoreId = 1 },
            new Product { ProductId = 3, InventoryId = 3, Name = "Greek Yogurt Plain", Description = "Nonfat plain Greek yogurt, 32 oz tub.", Department = "Fresh", DepartmentId = 20, UPC = 419000743, Inventory = 88, Size = 32m, Sell1For = 6.19m, Promotion = "", PromotionDescription = "", Store = "Riverside", StoreId = 2 },
            new Product { ProductId = 4, InventoryId = 4, Name = "Salted Butter Sticks", Description = "Grade AA salted butter, four sticks.", Department = "Fresh", DepartmentId = 20, UPC = 419000744, Inventory = 45, Size = 16m, Sell1For = 4.99m, Promotion = "", PromotionDescription = "", Store = "Northgate", StoreId = 3 },

            new Product { ProductId = 5, InventoryId = 5, Name = "Sourdough Boule", Description = "Hand shaped sourdough loaf baked in store.", Department = "Fresh", DepartmentId = 20, UPC = 722500115, Inventory = 30, Size = 24m, Sell1For = 5.99m, Promotion = "", PromotionDescription = "", Store = "Downtown", StoreId = 1 },
            new Product { ProductId = 6, InventoryId = 6, Name = "Whole Wheat Bread", Description = "Sliced 100% whole wheat sandwich bread.", Department = "Grocery", DepartmentId = 10, UPC = 722500116, Inventory = 76, Size = 20m, Sell1For = 3.49m, Promotion = "2 for $6", PromotionDescription = "Two loaves for six dollars.", Store = "Riverside", StoreId = 2 },
            new Product { ProductId = 7, InventoryId = 7, Name = "Blueberry Muffins 4ct", Description = "Bakery blueberry muffins, four pack.", Department = "Fresh", DepartmentId = 20, UPC = 722500117, Inventory = 22, Size = 16m, Sell1For = 4.79m, Promotion = "", PromotionDescription = "", Store = "Northgate", StoreId = 3 },
            new Product { ProductId = 8, InventoryId = 8, Name = "Butter Croissants 6ct", Description = "All butter croissants, six per pack.", Department = "Fresh", DepartmentId = 20, UPC = 722500118, Inventory = 18, Size = 12m, Sell1For = 6.49m, Promotion = "", PromotionDescription = "", Store = "Downtown", StoreId = 1 },

            new Product { ProductId = 9, InventoryId = 9, Name = "Orange Juice No Pulp", Description = "Not from concentrate orange juice, 52 oz.", Department = "Fresh", DepartmentId = 20, UPC = 250000451, Inventory = 95, Size = 52m, Sell1For = 4.99m, Promotion = "", PromotionDescription = "", Store = "Downtown", StoreId = 1 },
            new Product { ProductId = 10, InventoryId = 10, Name = "Cold Brew Coffee", Description = "Ready to drink cold brew, black, 32 oz.", Department = "Packaged", DepartmentId = 30, UPC = 250000452, Inventory = 54, Size = 32m, Sell1For = 7.99m, Promotion = "Save $2", PromotionDescription = "Two dollars off with store card.", Store = "Riverside", StoreId = 2 },
            new Product { ProductId = 11, InventoryId = 11, Name = "Sparkling Water 12pk", Description = "Unsweetened lime sparkling water, twelve cans.", Department = "Packaged", DepartmentId = 30, UPC = 250000453, Inventory = 140, Size = 144m, Sell1For = 5.99m, Promotion = "", PromotionDescription = "", Store = "Northgate", StoreId = 3 },
            new Product { ProductId = 12, InventoryId = 12, Name = "Green Tea Bags 40ct", Description = "Single origin green tea, forty bags.", Department = "Grocery", DepartmentId = 10, UPC = 250000454, Inventory = 67, Size = 3m, Sell1For = 4.29m, Promotion = "", PromotionDescription = "", Store = "Riverside", StoreId = 2 },

            new Product { ProductId = 13, InventoryId = 13, Name = "Bananas", Description = "Loose yellow bananas, sold by the pound.", Department = "Fresh", DepartmentId = 20, UPC = 400001111, Inventory = 320, Size = 1m, Sell1For = 0.69m, Promotion = "", PromotionDescription = "", Store = "Downtown", StoreId = 1 },
            new Product { ProductId = 14, InventoryId = 14, Name = "Honeycrisp Apples", Description = "Honeycrisp apples, sold by the pound.", Department = "Fresh", DepartmentId = 20, UPC = 400001112, Inventory = 210, Size = 1m, Sell1For = 2.49m, Promotion = "Save $1/lb", PromotionDescription = "One dollar off per pound this week.", Store = "Riverside", StoreId = 2 },
            new Product { ProductId = 15, InventoryId = 15, Name = "Baby Spinach 5oz", Description = "Triple washed baby spinach clamshell.", Department = "Fresh", DepartmentId = 20, UPC = 400001113, Inventory = 48, Size = 5m, Sell1For = 3.99m, Promotion = "", PromotionDescription = "", Store = "Northgate", StoreId = 3 },
            new Product { ProductId = 16, InventoryId = 16, Name = "Roma Tomatoes", Description = "Vine ripened roma tomatoes, by the pound.", Department = "Fresh", DepartmentId = 20, UPC = 400001114, Inventory = 175, Size = 1m, Sell1For = 1.89m, Promotion = "", PromotionDescription = "", Store = "Downtown", StoreId = 1 },

            new Product { ProductId = 17, InventoryId = 17, Name = "Kettle Chips Sea Salt", Description = "Kettle cooked potato chips with sea salt.", Department = "Packaged", DepartmentId = 30, UPC = 284000641, Inventory = 130, Size = 8m, Sell1For = 4.49m, Promotion = "2 for $7", PromotionDescription = "Two bags for seven dollars.", Store = "Riverside", StoreId = 2 },
            new Product { ProductId = 18, InventoryId = 18, Name = "Roasted Almonds 16oz", Description = "Dry roasted almonds, lightly salted.", Department = "Packaged", DepartmentId = 30, UPC = 284000642, Inventory = 72, Size = 16m, Sell1For = 9.99m, Promotion = "", PromotionDescription = "", Store = "Northgate", StoreId = 3 },
            new Product { ProductId = 19, InventoryId = 19, Name = "Dark Chocolate 70%", Description = "Single origin dark chocolate bar, 70% cacao.", Department = "Packaged", DepartmentId = 30, UPC = 284000643, Inventory = 96, Size = 3m, Sell1For = 3.29m, Promotion = "", PromotionDescription = "", Store = "Downtown", StoreId = 1 },
            new Product { ProductId = 20, InventoryId = 20, Name = "Pretzel Twists", Description = "Classic salted pretzel twists, family size.", Department = "Packaged", DepartmentId = 30, UPC = 284000644, Inventory = 58, Size = 16m, Sell1For = 3.79m, Promotion = "", PromotionDescription = "", Store = "Riverside", StoreId = 2 }
        ];
    }
}
