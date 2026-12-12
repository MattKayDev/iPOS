using iPOS.Shared.Models;

namespace iPOS.Shared.Services;

/// <summary>
/// Built-in UK takeaway demo catalogue mirroring supabase/seed.sql.
/// Used automatically when Supabase credentials are not yet configured.
/// </summary>
public static class DemoMenuCatalog
{
    public static (List<Category> Categories, List<MenuItem> Items) Create()
    {
        var catPizzas = Guid.Parse("10000000-0000-0000-0000-000000000001");
        var catBurgers = Guid.Parse("10000000-0000-0000-0000-000000000002");
        var catKebabs = Guid.Parse("10000000-0000-0000-0000-000000000003");
        var catGarlic = Guid.Parse("10000000-0000-0000-0000-000000000004");
        var catSides = Guid.Parse("10000000-0000-0000-0000-000000000005");
        var catDeals = Guid.Parse("10000000-0000-0000-0000-000000000006");
        var catDrinks = Guid.Parse("10000000-0000-0000-0000-000000000007");

        var categories = new List<Category>
        {
            new() { Id = catPizzas, Name = "Pizzas", Description = "Freshly stone-baked pizzas with homemade tomato sauce & mozzarella", SortOrder = 1 },
            new() { Id = catBurgers, Name = "Burgers", Description = "Flame-grilled beef & crispy chicken burgers in toasted brioche buns", SortOrder = 2 },
            new() { Id = catKebabs, Name = "Kebabs", Description = "Served in warm pitta or naan with fresh salad and choice of sauce", SortOrder = 3 },
            new() { Id = catGarlic, Name = "Garlic Bread", Description = "Freshly baked garlic breads & cheesy twists", SortOrder = 4 },
            new() { Id = catSides, Name = "Side Orders", Description = "Fries, onion rings, nuggets & dips", SortOrder = 5 },
            new() { Id = catDeals, Name = "Meal Deals", Description = "Great value bundles for one, two, or the whole family", SortOrder = 6 },
            new() { Id = catDrinks, Name = "Drinks", Description = "Chilled cans & 1.5L bottles", SortOrder = 7 },
        };

        var grpSize = new ModifierGroup
        {
            Id = Guid.Parse("20000000-0000-0000-0000-000000000001"),
            Name = "Choose Your Size",
            MinSelections = 1,
            MaxSelections = 1,
            Options =
            [
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000001"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000001"), Name = "10\" Regular", PriceDelta = 0.00m, SortOrder = 1 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000002"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000001"), Name = "12\" Large", PriceDelta = 2.50m, SortOrder = 2 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000003"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000001"), Name = "14\" X-Large", PriceDelta = 4.50m, SortOrder = 3 },
            ]
        };

        var grpCrust = new ModifierGroup
        {
            Id = Guid.Parse("20000000-0000-0000-0000-000000000002"),
            Name = "Choose Your Crust",
            MinSelections = 1,
            MaxSelections = 1,
            Options =
            [
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000011"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000002"), Name = "Original Thin", PriceDelta = 0.00m, SortOrder = 1 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000012"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000002"), Name = "Deep Pan", PriceDelta = 0.50m, SortOrder = 2 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000013"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000002"), Name = "Stuffed Crust", PriceDelta = 2.00m, SortOrder = 3 },
            ]
        };

        var grpToppings = new ModifierGroup
        {
            Id = Guid.Parse("20000000-0000-0000-0000-000000000003"),
            Name = "Add Extra Toppings",
            MinSelections = 0,
            MaxSelections = 5,
            Options =
            [
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000021"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000003"), Name = "Extra Cheese", PriceDelta = 1.20m, SortOrder = 1 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000022"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000003"), Name = "Pepperoni", PriceDelta = 1.50m, SortOrder = 2 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000023"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000003"), Name = "Jalapenos", PriceDelta = 1.00m, SortOrder = 3 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000024"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000003"), Name = "Mushrooms", PriceDelta = 1.00m, SortOrder = 4 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000025"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000003"), Name = "Red Onions", PriceDelta = 0.80m, SortOrder = 5 },
            ]
        };

        var grpBurgerSize = new ModifierGroup
        {
            Id = Guid.Parse("20000000-0000-0000-0000-000000000004"),
            Name = "Burger Size",
            MinSelections = 1,
            MaxSelections = 1,
            Options =
            [
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000031"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000004"), Name = "Quarter Pounder (1/4 lb)", PriceDelta = 0.00m, SortOrder = 1 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000032"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000004"), Name = "Half Pounder (1/2 lb)", PriceDelta = 1.80m, SortOrder = 2 },
            ]
        };

        var grpMeal = new ModifierGroup
        {
            Id = Guid.Parse("20000000-0000-0000-0000-000000000005"),
            Name = "Make It a Meal",
            MinSelections = 0,
            MaxSelections = 1,
            Options =
            [
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000041"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000005"), Name = "Add Regular Fries & Can", PriceDelta = 2.50m, SortOrder = 1 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000042"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000005"), Name = "Add Cheesy Fries & Can", PriceDelta = 3.30m, SortOrder = 2 },
            ]
        };

        var grpSalad = new ModifierGroup
        {
            Id = Guid.Parse("20000000-0000-0000-0000-000000000006"),
            Name = "Choose Your Salad",
            MinSelections = 0,
            MaxSelections = 5,
            Options =
            [
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000051"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000006"), Name = "All Salad", PriceDelta = 0.00m, SortOrder = 1 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000052"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000006"), Name = "No Onions", PriceDelta = 0.00m, SortOrder = 2 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000053"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000006"), Name = "No Tomatoes", PriceDelta = 0.00m, SortOrder = 3 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000054"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000006"), Name = "Lettuce Only", PriceDelta = 0.00m, SortOrder = 4 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000055"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000006"), Name = "No Salad", PriceDelta = 0.00m, SortOrder = 5 },
            ]
        };

        var grpSauce = new ModifierGroup
        {
            Id = Guid.Parse("20000000-0000-0000-0000-000000000007"),
            Name = "Choose Your Sauce",
            MinSelections = 1,
            MaxSelections = 2,
            Options =
            [
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000061"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000007"), Name = "Garlic Mayo", PriceDelta = 0.00m, SortOrder = 1 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000062"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000007"), Name = "Chilli Sauce", PriceDelta = 0.00m, SortOrder = 2 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000063"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000007"), Name = "Mint Yoghurt", PriceDelta = 0.00m, SortOrder = 3 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000064"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000007"), Name = "BBQ Sauce", PriceDelta = 0.00m, SortOrder = 4 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000065"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000007"), Name = "No Sauce", PriceDelta = 0.00m, SortOrder = 5 },
            ]
        };

        var grpDrink = new ModifierGroup
        {
            Id = Guid.Parse("20000000-0000-0000-0000-000000000008"),
            Name = "Choose Your Drink",
            MinSelections = 1,
            MaxSelections = 1,
            Options =
            [
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000071"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000008"), Name = "Cola (330ml)", PriceDelta = 0.00m, SortOrder = 1 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000072"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000008"), Name = "Diet Cola (330ml)", PriceDelta = 0.00m, SortOrder = 2 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000073"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000008"), Name = "Lemonade (330ml)", PriceDelta = 0.00m, SortOrder = 3 },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000074"), GroupId = Guid.Parse("20000000-0000-0000-0000-000000000008"), Name = "Orange Soda (330ml)", PriceDelta = 0.00m, SortOrder = 4 },
            ]
        };

        var pizzaModifiers = new List<ModifierGroup> { grpSize, grpCrust, grpToppings };
        var burgerModifiers = new List<ModifierGroup> { grpBurgerSize, grpMeal, grpSauce };
        var kebabModifiers = new List<ModifierGroup> { grpSalad, grpSauce };

        var items = new List<MenuItem>
        {
            // Pizzas (Half-and-Half enabled)
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000001"), CategoryId = catPizzas, Name = "Margherita", Description = "Rich tomato base with 100% mozzarella cheese and oregano", BasePrice = 8.50m, Allergens = ["Gluten", "Milk"], AllowHalfAndHalf = true, SortOrder = 1, ModifierGroups = pizzaModifiers },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000002"), CategoryId = catPizzas, Name = "Pepperoni Feast", Description = "Double pepperoni and extra mozzarella cheese", BasePrice = 10.50m, Allergens = ["Gluten", "Milk"], AllowHalfAndHalf = true, SortOrder = 2, ModifierGroups = pizzaModifiers },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000003"), CategoryId = catPizzas, Name = "BBQ Chicken", Description = "Smoky BBQ base, chargrilled chicken, red onions & sweetcorn", BasePrice = 10.90m, Allergens = ["Gluten", "Milk"], AllowHalfAndHalf = true, SortOrder = 3, ModifierGroups = pizzaModifiers },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000004"), CategoryId = catPizzas, Name = "Meat Feast", Description = "Pepperoni, spiced beef, ham, and chicken breast", BasePrice = 11.50m, Allergens = ["Gluten", "Milk"], AllowHalfAndHalf = true, SortOrder = 4, ModifierGroups = pizzaModifiers },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000005"), CategoryId = catPizzas, Name = "Veggie Supreme", Description = "Mushrooms, peppers, red onions, sweetcorn & black olives", BasePrice = 9.90m, Allergens = ["Gluten", "Milk"], AllowHalfAndHalf = true, SortOrder = 5, ModifierGroups = pizzaModifiers },

            // Burgers
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000011"), CategoryId = catBurgers, Name = "Classic Cheeseburger", Description = "Flame-grilled beef patty with melted cheddar, lettuce & burger sauce", BasePrice = 5.90m, Allergens = ["Gluten", "Milk", "Sesame", "Mustard"], SortOrder = 1, ModifierGroups = burgerModifiers },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000012"), CategoryId = catBurgers, Name = "Crispy Chicken Fillet", Description = "Southern-fried chicken breast fillet with mayo & crisp lettuce", BasePrice = 6.20m, Allergens = ["Gluten", "Eggs"], SortOrder = 2, ModifierGroups = burgerModifiers },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000013"), CategoryId = catBurgers, Name = "Peri-Peri Tower", Description = "Spicy peri chicken fillet with hash brown, cheese & peri mayo", BasePrice = 6.90m, Allergens = ["Gluten", "Milk", "Eggs"], SortOrder = 3, ModifierGroups = burgerModifiers },

            // Kebabs
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000021"), CategoryId = catKebabs, Name = "Donner Kebab", Description = "Seasoned lamb donner carved fresh in warm pitta bread", BasePrice = 7.50m, Allergens = ["Gluten", "Soya"], SortOrder = 1, ModifierGroups = kebabModifiers },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000022"), CategoryId = catKebabs, Name = "Chicken Tikka Kebab", Description = "Marinated chicken breast skewers grilled over charcoal", BasePrice = 8.50m, Allergens = ["Gluten", "Milk"], SortOrder = 2, ModifierGroups = kebabModifiers },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000023"), CategoryId = catKebabs, Name = "House Special Mix", Description = "Lamb donner, chicken tikka & seekh kebab on fresh naan", BasePrice = 11.20m, Allergens = ["Gluten", "Milk", "Soya"], SortOrder = 3, ModifierGroups = kebabModifiers },

            // Garlic Bread
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000031"), CategoryId = catGarlic, Name = "Garlic Bread (10\")", Description = "Fresh pizza dough brushed with garlic herb butter", BasePrice = 4.50m, Allergens = ["Gluten", "Milk"], SortOrder = 1 },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000032"), CategoryId = catGarlic, Name = "Cheesy Garlic Bread (10\")", Description = "Topped with garlic herb butter and melted mozzarella", BasePrice = 5.50m, Allergens = ["Gluten", "Milk"], SortOrder = 2 },

            // Side Orders
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000041"), CategoryId = catSides, Name = "Regular Fries", Description = "Golden skin-on French fries", BasePrice = 2.80m, SortOrder = 1 },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000042"), CategoryId = catSides, Name = "Cheesy Chips", Description = "Hot chips topped with melted mozzarella & cheddar", BasePrice = 4.20m, Allergens = ["Milk"], SortOrder = 2 },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000043"), CategoryId = catSides, Name = "Onion Rings (8 pcs)", Description = "Crispy battered onion rings", BasePrice = 3.50m, Allergens = ["Gluten"], SortOrder = 3 },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000044"), CategoryId = catSides, Name = "Chicken Nuggets (8 pcs)", Description = "Crispy 100% chicken breast nuggets with dip", BasePrice = 4.50m, Allergens = ["Gluten"], SortOrder = 4 },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000045"), CategoryId = catSides, Name = "Fresh Coleslaw Tub (Cold)", Description = "Chilled homemade creamy coleslaw (0% UK takeaway VAT)", BasePrice = 2.20m, Allergens = ["Eggs", "Mustard"], IsZeroRatedVat = true, SortOrder = 5 },

            // Meal Deals
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000051"), CategoryId = catDeals, Name = "Solo Pizza Deal", Description = "Any 10\" pizza, regular fries & a 330ml can", BasePrice = 11.99m, Allergens = ["Gluten", "Milk"], SortOrder = 1, ModifierGroups = [grpDrink] },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000052"), CategoryId = catDeals, Name = "Family Feast Box", Description = "Two 12\" pizzas, cheesy garlic bread, 2 regular fries & 1.5L bottle", BasePrice = 26.99m, Allergens = ["Gluten", "Milk"], SortOrder = 2 },

            // Drinks
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000061"), CategoryId = catDrinks, Name = "Cola Can (330ml)", Description = "Ice-cold 330ml can", BasePrice = 1.50m, SortOrder = 1 },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000062"), CategoryId = catDrinks, Name = "Lemonade Can (330ml)", Description = "Ice-cold 330ml can", BasePrice = 1.50m, SortOrder = 2 },
            new() { Id = Guid.Parse("40000000-0000-0000-0000-000000000063"), CategoryId = catDrinks, Name = "Cola Bottle (1.5L)", Description = "Chilled sharing bottle", BasePrice = 3.20m, SortOrder = 3 },
        };

        // Expand every category to 25 authentic UK takeaway products (175 total) for full-scale testing
        AppendExtraCategoryItems(items, catPizzas, 100, pizzaModifiers, allowHalf: true, zeroVat: false, [
            ("Hawaiian", "Ham, sweet pineapple & mozzarella", 10.20m, ["Gluten", "Milk"]),
            ("Hot & Spicy", "Spiced beef, jalapenos, red onions & green chillies", 10.80m, ["Gluten", "Milk"]),
            ("Farmhouse", "Smoked ham & fresh sliced mushrooms", 9.90m, ["Gluten", "Milk"]),
            ("Tuna & Sweetcorn", "Flaked tuna chunks, sweetcorn & red onion", 10.40m, ["Gluten", "Milk", "Fish"]),
            ("Tandoori Chicken", "Tandoori chicken, peppers, red onions & jalapenos", 11.20m, ["Gluten", "Milk"]),
            ("Mexican Heatwave", "Spiced beef, pepperoni, jalapenos & chilli flakes", 11.40m, ["Gluten", "Milk"]),
            ("Four Cheese", "Mozzarella, cheddar, parmesan & creamy ricotta", 10.50m, ["Gluten", "Milk"]),
            ("Donner Pizza", "Carved lamb donner, red onion & garlic drizzle", 11.50m, ["Gluten", "Milk", "Soya"]),
            ("Chicken & Mushroom", "Roast chicken breast & button mushrooms", 10.30m, ["Gluten", "Milk"]),
            ("Peri-Peri Chicken", "Flame-grilled peri chicken, peppers & peri swirl", 11.20m, ["Gluten", "Milk"]),
            ("Salami Milano", "Italian salami, black olives & fresh basil", 10.80m, ["Gluten", "Milk"]),
            ("Mediterranean Veg", "Courgette, aubergine, roasted peppers & feta", 10.60m, ["Gluten", "Milk"]),
            ("Seafood Special", "Prawns, tuna, anchovies & garlic butter drizzle", 11.90m, ["Gluten", "Milk", "Fish", "Crustaceans"]),
            ("Texas BBQ Melt", "Smoky BBQ sauce, bacon, chicken & sweetcorn", 11.40m, ["Gluten", "Milk"]),
            ("Mighty Meaty", "Pepperoni, ham, beef, sausage & smoky bacon", 12.20m, ["Gluten", "Milk"]),
            ("Garlic Mushroom", "Garlic butter base, double mushrooms & mozzarella", 9.80m, ["Gluten", "Milk"]),
            ("Kiev Special", "Garlic butter base, chicken, mushrooms & parsley", 10.90m, ["Gluten", "Milk"]),
            ("Cheeseburger Pizza", "Burger sauce base, spiced beef, gherkins & cheddar", 11.30m, ["Gluten", "Milk", "Mustard"]),
            ("Asian Style", "Keema mince, green chillies, coriander & onions", 11.50m, ["Gluten", "Milk"]),
            ("Calzone Folded", "Folded pizza stuffed with ham, mushrooms & tomato", 11.80m, ["Gluten", "Milk"])
        ]);

        AppendExtraCategoryItems(items, catBurgers, 200, burgerModifiers, allowHalf: false, zeroVat: false, [
            ("Double Cheeseburger", "Two flame-grilled beef patties with double cheddar", 7.40m, ["Gluten", "Milk", "Sesame", "Mustard"]),
            ("Bacon Cheeseburger", "Beef patty, crispy turkey rashers & cheddar", 6.90m, ["Gluten", "Milk", "Sesame"]),
            ("Spicy Bean Burger", "Crispy spiced vegetable & bean patty with mayo", 5.80m, ["Gluten", "Sesame", "Eggs"]),
            ("Halloumi Burger", "Grilled halloumi cheese, sweet chilli & lettuce", 6.80m, ["Gluten", "Milk", "Sesame"]),
            ("BBQ Stack Burger", "Beef patty, onion rings, cheddar & smoky BBQ", 7.20m, ["Gluten", "Milk", "Sesame"]),
            ("Mexican Chilli Burger", "Beef patty, jalapenos, nacho cheese & salsa", 7.10m, ["Gluten", "Milk", "Sesame"]),
            ("Fish Fillet Burger", "Crispy battered cod fillet with tartare sauce", 6.40m, ["Gluten", "Fish", "Eggs", "Sesame"]),
            ("Hawaiian Beef Burger", "Beef patty, grilled pineapple ring & cheddar", 6.60m, ["Gluten", "Milk", "Sesame"]),
            ("Hash Brown Stack", "Beef patty, golden hash brown & melted cheese", 7.00m, ["Gluten", "Milk", "Sesame"]),
            ("Zinger Crunch Burger", "Fiery southern-fried chicken fillet & spicy mayo", 6.80m, ["Gluten", "Eggs", "Sesame"]),
            ("Grilled Chicken Burger", "Chargrilled herb chicken breast & garlic mayo", 6.70m, ["Gluten", "Eggs", "Sesame"]),
            ("Donner Smash Burger", "Beef patty topped with carved lamb donner", 7.90m, ["Gluten", "Milk", "Soya", "Sesame"]),
            ("Triple Smash Burger", "Three smashed beef patties & triple American cheese", 8.90m, ["Gluten", "Milk", "Sesame"]),
            ("Garlic Mushroom Burger", "Beef patty, sauteed garlic mushrooms & Swiss cheese", 7.10m, ["Gluten", "Milk", "Sesame"]),
            ("Supreme Chicken Tower", "Crispy chicken, hash brown, cheddar & mayo", 7.30m, ["Gluten", "Milk", "Eggs", "Sesame"]),
            ("Veggie Deluxe Burger", "Garden vegetable patty with crisp salad & ketchup", 5.60m, ["Gluten", "Sesame"]),
            ("Steakhouse Melt", "Angus beef patty, caramelised onions & pepper sauce", 7.80m, ["Gluten", "Milk", "Sesame"]),
            ("Buffalo Chicken Burger", "Crispy chicken tossed in tangy buffalo glaze", 7.00m, ["Gluten", "Milk", "Celery", "Sesame"]),
            ("Katsu Chicken Burger", "Panko chicken fillet with mild katsu curry mayo", 7.20m, ["Gluten", "Eggs", "Mustard", "Sesame"]),
            ("Truffle Swiss Burger", "Beef patty, Swiss cheese & black pepper mayo", 8.20m, ["Gluten", "Milk", "Eggs", "Sesame"]),
            ("Junior Kids Burger", "Plain flame-grilled beef burger in soft bun", 4.20m, ["Gluten", "Sesame"]),
            ("Monster Mixed Grill Burger", "Beef patty, chicken fillet & donner meat", 9.20m, ["Gluten", "Milk", "Soya", "Sesame"])
        ]);

        AppendExtraCategoryItems(items, catKebabs, 300, kebabModifiers, allowHalf: false, zeroVat: false, [
            ("Chicken Donner Kebab", "Seasoned chicken donner carved fresh in warm pitta", 7.80m, ["Gluten", "Soya"]),
            ("Mixed Donner Kebab", "Half lamb donner, half chicken donner in pitta", 8.40m, ["Gluten", "Soya"]),
            ("Lamb Shish Kebab", "Charcoal-grilled marinated lamb cubes on pitta", 9.50m, ["Gluten"]),
            ("Seekh Kebab Wrap", "Two spiced minced lamb skewers in fresh naan", 8.20m, ["Gluten"]),
            ("Kofta Kebab", "Chargrilled spiced lamb kofta with salad & sauce", 8.60m, ["Gluten"]),
            ("Donner Meat & Chips", "Generous tray of lamb donner over hot chips", 7.90m, ["Soya"]),
            ("Chicken Donner & Chips", "Sliced chicken donner over golden skin-on chips", 8.20m, ["Soya"]),
            ("Mixed Meat & Chips", "Lamb & chicken donner tray over chips with sauce", 8.80m, ["Soya"]),
            ("Large Donner on Naan", "Carved lamb donner on freshly baked clay-oven naan", 8.90m, ["Gluten", "Milk", "Soya"]),
            ("Chicken Tikka on Naan", "Chargrilled tikka pieces on fluffy garlic naan", 9.60m, ["Gluten", "Milk"]),
            ("Peri Chicken Kebab", "Flame-grilled peri-peri chicken strips in pitta", 8.80m, ["Gluten"]),
            ("Falafel Kebab (V)", "Crispy chickpea falafel with hummus & salad", 7.20m, ["Gluten", "Sesame"]),
            ("Halloumi Kebab (V)", "Grilled halloumi slices in warm pitta with sweet chilli", 7.90m, ["Gluten", "Milk"]),
            ("Donner Wrap", "Lamb donner rolled in toasted tortilla wrap", 7.40m, ["Gluten", "Soya"]),
            ("Chicken Tikka Wrap", "Tikka chicken, salad & mint yoghurt in wrap", 8.00m, ["Gluten", "Milk"]),
            ("Mixed Grill Platter", "Lamb shish, chicken tikka, seekh & donner with naan", 14.50m, ["Gluten", "Milk", "Soya"]),
            ("Chef Special Kebab", "Lamb donner, shish & chicken tikka with grilled peppers", 12.50m, ["Gluten", "Milk", "Soya"]),
            ("Spicy Naga Donner", "Lamb donner stir-fried with onions & fiery naga chilli", 9.20m, ["Gluten", "Soya"]),
            ("BBQ Donner Tray", "Stir-fried lamb donner in smoky BBQ glaze", 8.90m, ["Soya"]),
            ("Garlic Donner Stir-Fry", "Lamb donner wok-tossed with garlic butter & herbs", 9.10m, ["Milk", "Soya"]),
            ("Mini Donner Tray", "Snack-size lamb donner meat tray", 5.20m, ["Soya"]),
            ("King Kebab Feast", "Double mixed meat, 2 naans, chips & 2 pots of sauce", 17.90m, ["Gluten", "Milk", "Soya"])
        ]);

        AppendExtraCategoryItems(items, catGarlic, 400, [], allowHalf: false, zeroVat: false, [
            ("Garlic Bread (12\")", "12-inch stone-baked pizza base with garlic butter", 5.50m, ["Gluten", "Milk"]),
            ("Cheesy Garlic Bread (12\")", "12-inch garlic bread loaded with mozzarella", 6.80m, ["Gluten", "Milk"]),
            ("Garlic Bread Tomato (10\")", "Garlic butter & rich homemade tomato base", 5.20m, ["Gluten", "Milk"]),
            ("Garlic Bread Tomato (12\")", "12-inch garlic & herbed tomato bread", 6.20m, ["Gluten", "Milk"]),
            ("Garlic Bread Supreme (10\")", "Garlic butter, mozzarella, mushrooms & red onion", 6.20m, ["Gluten", "Milk"]),
            ("Garlic Bread Jalapeno (10\")", "Cheesy garlic bread topped with sliced jalapenos", 5.90m, ["Gluten", "Milk"]),
            ("Garlic Bread Sweetcorn (10\")", "Cheesy garlic bread with golden sweetcorn", 5.80m, ["Gluten", "Milk"]),
            ("Garlic Bread Donner (10\")", "Cheesy garlic bread topped with lamb donner", 7.20m, ["Gluten", "Milk", "Soya"]),
            ("Garlic Bread Pepperoni (10\")", "Cheesy garlic bread topped with crispy pepperoni", 6.90m, ["Gluten", "Milk"]),
            ("Garlic Bread Slices (4 pcs)", "Toasted French baguette slices with herb butter", 3.50m, ["Gluten", "Milk"]),
            ("Cheesy Baguette Slices (4 pcs)", "Toasted garlic baguette melted with cheddar", 4.40m, ["Gluten", "Milk"]),
            ("Garlic Dough Balls (6 pcs)", "Warm baked dough balls brushed with garlic butter", 4.60m, ["Gluten", "Milk"]),
            ("Cheesy Dough Balls (6 pcs)", "Dough balls baked with melted mozzarella", 5.40m, ["Gluten", "Milk"]),
            ("Garlic Pizza Twists (6 pcs)", "Hand-twisted garlic herb dough sticks", 4.90m, ["Gluten", "Milk"]),
            ("Pesto Garlic Bread (10\")", "Basil pesto, garlic butter & mozzarella", 6.10m, ["Gluten", "Milk", "Nuts"]),
            ("Chilli Cheese Garlic Bread", "Garlic butter, mozzarella & crushed red chillies", 5.90m, ["Gluten", "Milk"]),
            ("BBQ Cheese Garlic Bread", "Garlic bread with mozzarella & smoky BBQ swirl", 6.00m, ["Gluten", "Milk"]),
            ("Caramelised Onion Garlic Bread", "Sweet red onion chutney & melted cheese", 6.20m, ["Gluten", "Milk"]),
            ("Stuffed Crust Garlic Bread", "10-inch cheesy garlic bread with cheese-stuffed crust", 7.40m, ["Gluten", "Milk"]),
            ("Garlic Tear & Share (14\")", "Giant 14-inch sharing garlic & mozzarella bread", 8.20m, ["Gluten", "Milk"]),
            ("Vegan Garlic Bread (10\")", "Dairy-free garlic olive oil & rosemary flatbread", 4.80m, ["Gluten"]),
            ("Garlic Butter Flatbread", "Chargrilled flatbread brushed with warm garlic herb", 3.90m, ["Gluten", "Milk"]),
            ("Garlic Bread Half-Half", "Half tomato garlic, half cheesy garlic (12\")", 6.60m, ["Gluten", "Milk"])
        ]);

        AppendExtraCategoryItems(items, catSides, 500, [], allowHalf: false, zeroVat: false, [
            ("Large Fries", "Generous portion of golden skin-on fries", 3.60m, []),
            ("Curly Fries", "Seasoned crispy spiral-cut potato fries", 3.90m, ["Gluten"]),
            ("Peri-Peri Fries", "Fries dusted with fiery peri-peri seasoning", 3.40m, []),
            ("Mozzarella Sticks (6 pcs)", "Crispy breaded melting mozzarella fingers", 4.80m, ["Gluten", "Milk"]),
            ("Jalapeno Cream Poppers (6 pcs)", "Breaded jalapenos stuffed with cream cheese", 4.90m, ["Gluten", "Milk"]),
            ("BBQ Chicken Wings (6 pcs)", "Glazed smoky BBQ roasted chicken wings", 5.60m, ["Celery"]),
            ("Hot & Spicy Wings (6 pcs)", "Crispy southern-fried spicy chicken wings", 5.60m, ["Gluten"]),
            ("Chicken Strips (5 pcs)", "Crispy buttermilk chicken breast goujons", 5.40m, ["Gluten", "Milk"]),
            ("Popcorn Chicken", "Bite-sized crispy seasoned chicken pieces", 4.60m, ["Gluten"]),
            ("Potato Wedges", "Herbed baked potato wedges with garlic dip", 3.90m, ["Milk"]),
            ("Halloumi Fries (6 pcs)", "Golden fried Cypriot halloumi sticks", 5.20m, ["Milk"]),
            ("Hash Browns (4 pcs)", "Crispy golden shredded potato triangles", 3.20m, []),
            ("Samosa Veg (3 pcs)", "Crispy pastry triangles filled with spiced veg", 3.80m, ["Gluten"]),
            ("Chicken Pakora (6 pcs)", "Spiced gram-flour battered chicken bites", 4.90m, []),
            ("Garlic Mayo Dip", "House creamy garlic mayonnaise pot", 1.00m, ["Eggs", "Mustard"]),
            ("Chilli Sauce Dip", "Homemade fiery takeaway kebab chilli pot", 1.00m, []),
            ("BBQ Dip", "Smoky hickory barbecue dip pot", 1.00m, []),
            ("Mint Yoghurt Dip", "Cool cucumber & mint yoghurt pot", 1.00m, ["Milk"]),
            ("Loaded Donner Fries", "Fries topped with lamb donner, cheese & sauces", 6.80m, ["Milk", "Soya"]),
            ("Fresh Garden Salad Box (Cold)", "Crisp lettuce, tomato, cucumber & red onion (0% VAT)", 3.20m, [])
        ]);
        // Mark the cold salad box as 0% UK takeaway VAT
        items[^1].IsZeroRatedVat = true;

        AppendExtraCategoryItems(items, catDeals, 600, [grpDrink], allowHalf: false, zeroVat: false, [
            ("Two 10\" Pizza Deal", "Any two 10\" pizzas + garlic bread + 2 cans", 19.99m, ["Gluten", "Milk"]),
            ("Two 12\" Pizza Deal", "Any two 12\" pizzas + cheesy garlic bread + 1.5L bottle", 24.99m, ["Gluten", "Milk"]),
            ("Two 14\" Mega Deal", "Any two 14\" pizzas + 2 fries + 6 wings + 1.5L bottle", 31.99m, ["Gluten", "Milk"]),
            ("Burger Meal For One", "Any burger + regular fries + 330ml can", 8.99m, ["Gluten", "Milk", "Sesame"]),
            ("Double Burger Bundle", "Two cheeseburgers + 2 fries + 6 nuggets + 2 cans", 16.99m, ["Gluten", "Milk", "Sesame"]),
            ("Kebab Night For One", "Donner or chicken kebab + fries + 330ml can", 10.49m, ["Gluten", "Soya"]),
            ("Kebab Feast For Two", "2 kebabs + cheesy chips + garlic bread + 2 cans", 21.99m, ["Gluten", "Milk", "Soya"]),
            ("Friday Night Box", "12\" pizza + donner meat & chips + 6 wings + 1.5L bottle", 22.99m, ["Gluten", "Milk", "Soya"]),
            ("Student Saver Deal", "10\" Margherita or Pepperoni + fries + can", 10.99m, ["Gluten", "Milk"]),
            ("Lunchtime Express", "Any single burger or wrap + fries + can", 7.99m, ["Gluten", "Sesame"]),
            ("Pizza & Wings Combo", "12\" pizza + 6 spicy wings + garlic dip + can", 15.99m, ["Gluten", "Milk"]),
            ("Pizza & Strips Combo", "12\" pizza + 5 chicken strips + fries + can", 16.49m, ["Gluten", "Milk"]),
            ("Date Night Bundle", "Two 10\" pizzas + cheesy dough balls + 2 dips + 2 cans", 22.49m, ["Gluten", "Milk"]),
            ("Party Pack (3x 12\")", "Three 12\" pizzas + 2 garlic breads + 1.5L bottle", 34.99m, ["Gluten", "Milk"]),
            ("Mega Party Pack (4x 12\")", "Four 12\" pizzas + 2 fries + 12 wings + 2x 1.5L bottles", 46.99m, ["Gluten", "Milk"]),
            ("Kebab & Pizza Mix", "12\" pizza + large donner kebab + fries + 1.5L bottle", 23.49m, ["Gluten", "Milk", "Soya"]),
            ("Chicken Lover Box", "Crispy chicken burger + 5 strips + 6 wings + fries + can", 14.99m, ["Gluten", "Milk", "Eggs"]),
            ("Veggie Night In", "12\" Veggie Supreme + garlic bread + onion rings + can", 16.99m, ["Gluten", "Milk"]),
            ("Kids Happy Box", "4 chicken nuggets or kids burger + fries + drink", 5.99m, ["Gluten"]),
            ("Munchy Box 10\"", "10\" box packed with donner, tikka, chips, wings, naan & dips", 14.99m, ["Gluten", "Milk", "Soya"]),
            ("Munchy Box 12\" XL", "12\" sharing box packed with mixed meats, chips, onion rings & dips", 19.99m, ["Gluten", "Milk", "Soya"]),
            ("Big Match Bundle", "Two 14\" pizzas + loaded fries + 12 wings + 1.5L bottle", 35.99m, ["Gluten", "Milk", "Soya"]),
            ("Late Night Cravings", "10\" pizza + cheesy chips + garlic mayo + can", 13.49m, ["Gluten", "Milk"])
        ]);

        AppendExtraCategoryItems(items, catDrinks, 700, [], allowHalf: false, zeroVat: false, [
            ("Diet Cola Can (330ml)", "Sugar-free ice-cold 330ml can", 1.50m, []),
            ("Orange Soda Can (330ml)", "Chilled orange fizzy 330ml can", 1.50m, []),
            ("Cherry Cola Can (330ml)", "Chilled cherry cola 330ml can", 1.60m, []),
            ("Ginger Beer Can (330ml)", "Fiery ginger beer 330ml can", 1.60m, []),
            ("Mango Rubicon (330ml)", "Sparkling mango fruit drink can", 1.70m, []),
            ("Passion Fruit Rubicon (330ml)", "Sparkling passion fruit drink can", 1.70m, []),
            ("Guava Rubicon (330ml)", "Sparkling guava fruit drink can", 1.70m, []),
            ("Irn-Bru Can (330ml)", "Chilled Scottish classic 330ml can", 1.60m, []),
            ("Vimto Can (330ml)", "Sparkling mixed fruit 330ml can", 1.60m, []),
            ("7Up Can (330ml)", "Crisp lemon & lime 330ml can", 1.50m, []),
            ("Pepsi Max Can (330ml)", "Maximum taste, no sugar 330ml can", 1.50m, []),
            ("Tango Apple Can (330ml)", "Tangy sparkling apple 330ml can", 1.50m, []),
            ("Diet Cola Bottle (1.5L)", "Chilled sharing bottle", 3.20m, []),
            ("Lemonade Bottle (1.5L)", "Chilled 1.5L sharing bottle", 3.00m, []),
            ("Orange Soda Bottle (1.5L)", "Chilled 1.5L sharing bottle", 3.20m, []),
            ("Still Mineral Water (500ml)", "Chilled spring water (0% UK takeaway VAT)", 1.30m, []),
            ("Sparkling Water (500ml)", "Chilled sparkling water", 1.40m, []),
            ("Fresh Orange Juice (330ml)", "100% chilled orange juice", 2.20m, []),
            ("Fresh Apple Juice (330ml)", "100% chilled pressed apple juice", 2.20m, []),
            ("Strawberry Milkshake (Cold)", "Thick creamy strawberry shake (0% VAT)", 3.80m, ["Milk"]),
            ("Chocolate Milkshake (Cold)", "Thick creamy chocolate shake (0% VAT)", 3.80m, ["Milk"]),
            ("Vanilla Milkshake (Cold)", "Thick creamy vanilla shake (0% VAT)", 3.80m, ["Milk"])
        ]);
        // Mark still water & cold milkshakes as 0% UK takeaway VAT
        foreach (var coldDrink in items.Where(i => i.Name.Contains("(Cold)", StringComparison.OrdinalIgnoreCase) || i.Name.Contains("Still Mineral Water", StringComparison.OrdinalIgnoreCase)))
        {
            coldDrink.IsZeroRatedVat = true;
        }

        return (categories, items);
    }

    private static void AppendExtraCategoryItems(
        List<MenuItem> items,
        Guid categoryId,
        int idSeedBase,
        List<ModifierGroup> modifiers,
        bool allowHalf,
        bool zeroVat,
        (string Name, string Desc, decimal Price, string[] Allergens)[] defs)
    {
        var existingCount = items.Count(i => i.CategoryId == categoryId);
        for (var i = 0; i < defs.Length; i++)
        {
            var d = defs[i];
            items.Add(new MenuItem
            {
                Id = Guid.Parse($"40000000-0000-0000-0000-{(idSeedBase + i + 1):D12}"),
                CategoryId = categoryId,
                Name = d.Name,
                Description = d.Desc,
                BasePrice = d.Price,
                Allergens = d.Allergens.ToList(),
                AllowHalfAndHalf = allowHalf,
                IsZeroRatedVat = zeroVat,
                SortOrder = existingCount + i + 1,
                ModifierGroups = modifiers
            });
        }
    }
}
