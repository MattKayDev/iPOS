-- =============================================================================
-- iPOS v2 - Sample UK Takeaway Seed Data
-- File: supabase/seed.sql
-- =============================================================================

-- Clear existing catalogue data (idempotent re-seed for local dev)
TRUNCATE TABLE public.item_modifier_groups,
               public.modifier_options,
               public.modifier_groups,
               public.menu_items,
               public.categories
RESTART IDENTITY CASCADE;

-- -----------------------------------------------------------------------------
-- 1. Categories (inspired by legacy iPOS UK takeaway categories)
-- -----------------------------------------------------------------------------
INSERT INTO public.categories (id, name, description, sort_order, is_active) VALUES
    ('10000000-0000-0000-0000-000000000001', 'Pizzas',       'Freshly stone-baked pizzas with homemade tomato sauce & mozzarella', 1, TRUE),
    ('10000000-0000-0000-0000-000000000002', 'Burgers',      'Flame-grilled beef & crispy chicken burgers in toasted brioche buns', 2, TRUE),
    ('10000000-0000-0000-0000-000000000003', 'Kebabs',       'Served in warm pitta or naan with fresh salad and choice of sauce',   3, TRUE),
    ('10000000-0000-0000-0000-000000000004', 'Garlic Bread', 'Freshly baked garlic breads & cheesy twists',                         4, TRUE),
    ('10000000-0000-0000-0000-000000000005', 'Side Orders',  'Fries, onion rings, nuggets & dips',                                  5, TRUE),
    ('10000000-0000-0000-0000-000000000006', 'Meal Deals',   'Great value bundles for one, two, or the whole family',               6, TRUE),
    ('10000000-0000-0000-0000-000000000007', 'Drinks',       'Chilled cans & 1.5L bottles',                                         7, TRUE);

-- -----------------------------------------------------------------------------
-- 2. Modifier Groups
-- -----------------------------------------------------------------------------
INSERT INTO public.modifier_groups (id, name, min_selections, max_selections) VALUES
    ('20000000-0000-0000-0000-000000000001', 'Choose Your Size',        1, 1),
    ('20000000-0000-0000-0000-000000000002', 'Choose Your Crust',       1, 1),
    ('20000000-0000-0000-0000-000000000003', 'Add Extra Toppings',      0, 5),
    ('20000000-0000-0000-0000-000000000004', 'Burger Size',             1, 1),
    ('20000000-0000-0000-0000-000000000005', 'Make It a Meal',          0, 1),
    ('20000000-0000-0000-0000-000000000006', 'Choose Your Salad',       0, 5),
    ('20000000-0000-0000-0000-000000000007', 'Choose Your Sauce',       1, 2),
    ('20000000-0000-0000-0000-000000000008', 'Choose Your Drink',       1, 1);

-- -----------------------------------------------------------------------------
-- 3. Modifier Options
-- -----------------------------------------------------------------------------
INSERT INTO public.modifier_options (id, group_id, name, price_delta, sort_order) VALUES
    -- Pizza Size
    ('30000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001', '10" Regular', 0.00, 1),
    ('30000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000001', '12" Large',   2.50, 2),
    ('30000000-0000-0000-0000-000000000003', '20000000-0000-0000-0000-000000000001', '14" X-Large', 4.50, 3),

    -- Pizza Crust
    ('30000000-0000-0000-0000-000000000011', '20000000-0000-0000-0000-000000000002', 'Original Thin', 0.00, 1),
    ('30000000-0000-0000-0000-000000000012', '20000000-0000-0000-0000-000000000002', 'Deep Pan',      0.50, 2),
    ('30000000-0000-0000-0000-000000000013', '20000000-0000-0000-0000-000000000002', 'Stuffed Crust', 2.00, 3),

    -- Extra Pizza Toppings
    ('30000000-0000-0000-0000-000000000021', '20000000-0000-0000-0000-000000000003', 'Extra Cheese', 1.20, 1),
    ('30000000-0000-0000-0000-000000000022', '20000000-0000-0000-0000-000000000003', 'Pepperoni',    1.50, 2),
    ('30000000-0000-0000-0000-000000000023', '20000000-0000-0000-0000-000000000003', 'Jalapenos',    1.00, 3),
    ('30000000-0000-0000-0000-000000000024', '20000000-0000-0000-0000-000000000003', 'Mushrooms',    1.00, 4),
    ('30000000-0000-0000-0000-000000000025', '20000000-0000-0000-0000-000000000003', 'Red Onions',   0.80, 5),

    -- Burger Size
    ('30000000-0000-0000-0000-000000000031', '20000000-0000-0000-0000-000000000004', 'Quarter Pounder (1/4 lb)', 0.00, 1),
    ('30000000-0000-0000-0000-000000000032', '20000000-0000-0000-0000-000000000004', 'Half Pounder (1/2 lb)',    1.80, 2),

    -- Make It a Meal
    ('30000000-0000-0000-0000-000000000041', '20000000-0000-0000-0000-000000000005', 'Add Regular Fries & Can', 2.50, 1),
    ('30000000-0000-0000-0000-000000000042', '20000000-0000-0000-0000-000000000005', 'Add Cheesy Fries & Can',  3.30, 2),

    -- Salad Options
    ('30000000-0000-0000-0000-000000000051', '20000000-0000-0000-0000-000000000006', 'All Salad',   0.00, 1),
    ('30000000-0000-0000-0000-000000000052', '20000000-0000-0000-0000-000000000006', 'No Onions',   0.00, 2),
    ('30000000-0000-0000-0000-000000000053', '20000000-0000-0000-0000-000000000006', 'No Tomatoes', 0.00, 3),
    ('30000000-0000-0000-0000-000000000054', '20000000-0000-0000-0000-000000000006', 'Lettuce Only', 0.00, 4),
    ('30000000-0000-0000-0000-000000000055', '20000000-0000-0000-0000-000000000006', 'No Salad',    0.00, 5),

    -- Sauce Options
    ('30000000-0000-0000-0000-000000000061', '20000000-0000-0000-0000-000000000007', 'Garlic Mayo', 0.00, 1),
    ('30000000-0000-0000-0000-000000000062', '20000000-0000-0000-0000-000000000007', 'Chilli Sauce', 0.00, 2),
    ('30000000-0000-0000-0000-000000000063', '20000000-0000-0000-0000-000000000007', 'Mint Yoghurt', 0.00, 3),
    ('30000000-0000-0000-0000-000000000064', '20000000-0000-0000-0000-000000000007', 'BBQ Sauce',   0.00, 4),
    ('30000000-0000-0000-0000-000000000065', '20000000-0000-0000-0000-000000000007', 'No Sauce',    0.00, 5),

    -- Meal Drink
    ('30000000-0000-0000-0000-000000000071', '20000000-0000-0000-0000-000000000008', 'Cola (330ml)',       0.00, 1),
    ('30000000-0000-0000-0000-000000000072', '20000000-0000-0000-0000-000000000008', 'Diet Cola (330ml)',  0.00, 2),
    ('30000000-0000-0000-0000-000000000073', '20000000-0000-0000-0000-000000000008', 'Lemonade (330ml)',   0.00, 3),
    ('30000000-0000-0000-0000-000000000074', '20000000-0000-0000-0000-000000000008', 'Orange Soda (330ml)', 0.00, 4);

-- -----------------------------------------------------------------------------
-- 4. Menu Items
-- -----------------------------------------------------------------------------
INSERT INTO public.menu_items (id, category_id, name, description, base_price, allergens, is_available, sort_order) VALUES
    -- Pizzas
    ('40000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001', 'Margherita',       'Rich tomato base with 100% mozzarella cheese and oregano',                8.50, ARRAY['Gluten', 'Dairy'], TRUE, 1),
    ('40000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000001', 'Pepperoni Feast',  'Double pepperoni and extra mozzarella cheese',                           10.50, ARRAY['Gluten', 'Dairy'], TRUE, 2),
    ('40000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000001', 'BBQ Chicken',      'Smoky BBQ base, chargrilled chicken, red onions & sweetcorn',            10.90, ARRAY['Gluten', 'Dairy'], TRUE, 3),
    ('40000000-0000-0000-0000-000000000004', '10000000-0000-0000-0000-000000000001', 'Meat Feast',       'Pepperoni, spiced beef, ham, and chicken breast',                        11.50, ARRAY['Gluten', 'Dairy'], TRUE, 4),
    ('40000000-0000-0000-0000-000000000005', '10000000-0000-0000-0000-000000000001', 'Veggie Supreme',   'Mushrooms, peppers, red onions, sweetcorn & black olives',                9.90, ARRAY['Gluten', 'Dairy'], TRUE, 5),

    -- Burgers
    ('40000000-0000-0000-0000-000000000011', '10000000-0000-0000-0000-000000000002', 'Classic Cheeseburger', 'Flame-grilled beef patty with melted cheddar, lettuce & burger sauce', 5.90, ARRAY['Gluten', 'Dairy', 'Sesame'], TRUE, 1),
    ('40000000-0000-0000-0000-000000000012', '10000000-0000-0000-0000-000000000002', 'Crispy Chicken Fillet', 'Southern-fried chicken breast fillet with mayo & crisp lettuce',      6.20, ARRAY['Gluten', 'Eggs'], TRUE, 2),
    ('40000000-0000-0000-0000-000000000013', '10000000-0000-0000-0000-000000000002', 'Peri-Peri Tower',      'Spicy peri chicken fillet with hash brown, cheese & peri mayo',        6.90, ARRAY['Gluten', 'Dairy', 'Eggs'], TRUE, 3),

    -- Kebabs
    ('40000000-0000-0000-0000-000000000021', '10000000-0000-0000-0000-000000000003', 'Donner Kebab',         'Seasoned lamb donner carved fresh in warm pitta bread',                7.50, ARRAY['Gluten'], TRUE, 1),
    ('40000000-0000-0000-0000-000000000022', '10000000-0000-0000-0000-000000000003', 'Chicken Tikka Kebab',  'Marinated chicken breast skewers grilled over charcoal',               8.50, ARRAY['Gluten', 'Dairy'], TRUE, 2),
    ('40000000-0000-0000-0000-000000000023', '10000000-0000-0000-0000-000000000003', 'House Special Mix',    'Lamb donner, chicken tikka & seekh kebab on fresh naan',              11.20, ARRAY['Gluten', 'Dairy'], TRUE, 3),

    -- Garlic Bread
    ('40000000-0000-0000-0000-000000000031', '10000000-0000-0000-0000-000000000004', 'Garlic Bread (10")',        'Fresh pizza dough brushed with garlic herb butter',               4.50, ARRAY['Gluten', 'Dairy'], TRUE, 1),
    ('40000000-0000-0000-0000-000000000032', '10000000-0000-0000-0000-000000000004', 'Cheesy Garlic Bread (10")', 'Topped with garlic herb butter and melted mozzarella',            5.50, ARRAY['Gluten', 'Dairy'], TRUE, 2),

    -- Side Orders
    ('40000000-0000-0000-0000-000000000041', '10000000-0000-0000-0000-000000000005', 'Regular Fries',        'Golden skin-on French fries',                                          2.80, ARRAY[]::TEXT[], TRUE, 1),
    ('40000000-0000-0000-0000-000000000042', '10000000-0000-0000-0000-000000000005', 'Cheesy Chips',         'Hot chips topped with melted mozzarella & cheddar',                    4.20, ARRAY['Dairy'], TRUE, 2),
    ('40000000-0000-0000-0000-000000000043', '10000000-0000-0000-0000-000000000005', 'Onion Rings (8 pcs)',  'Crispy battered onion rings',                                          3.50, ARRAY['Gluten'], TRUE, 3),
    ('40000000-0000-0000-0000-000000000044', '10000000-0000-0000-0000-000000000005', 'Chicken Nuggets (8 pcs)', 'Crispy 100% chicken breast nuggets with dip',                       4.50, ARRAY['Gluten'], TRUE, 4),

    -- Meal Deals
    ('40000000-0000-0000-0000-000000000051', '10000000-0000-0000-0000-000000000006', 'Solo Pizza Deal',      'Any 10" pizza, regular fries & a 330ml can',                          11.99, ARRAY['Gluten', 'Dairy'], TRUE, 1),
    ('40000000-0000-0000-0000-000000000052', '10000000-0000-0000-0000-000000000006', 'Family Feast Box',     'Two 12" pizzas, cheesy garlic bread, 2 regular fries & 1.5L bottle',  26.99, ARRAY['Gluten', 'Dairy'], TRUE, 2),

    -- Drinks
    ('40000000-0000-0000-0000-000000000061', '10000000-0000-0000-0000-000000000007', 'Cola Can (330ml)',       'Ice-cold 330ml can',                                                 1.50, ARRAY[]::TEXT[], TRUE, 1),
    ('40000000-0000-0000-0000-000000000062', '10000000-0000-0000-0000-000000000007', 'Lemonade Can (330ml)',   'Ice-cold 330ml can',                                                 1.50, ARRAY[]::TEXT[], TRUE, 2),
    ('40000000-0000-0000-0000-000000000063', '10000000-0000-0000-0000-000000000007', 'Cola Bottle (1.5L)',     'Chilled sharing bottle',                                             3.20, ARRAY[]::TEXT[], TRUE, 3);

-- -----------------------------------------------------------------------------
-- 5. Link Menu Items to Modifier Groups
-- -----------------------------------------------------------------------------
-- All Pizzas -> Size, Crust, Extra Toppings
INSERT INTO public.item_modifier_groups (menu_item_id, modifier_group_id, sort_order)
SELECT mi.id, mg.id, mg.sort_ord
FROM public.menu_items mi
CROSS JOIN (
    VALUES
        ('20000000-0000-0000-0000-000000000001'::UUID, 1),
        ('20000000-0000-0000-0000-000000000002'::UUID, 2),
        ('20000000-0000-0000-0000-000000000003'::UUID, 3)
) AS mg(id, sort_ord)
WHERE mi.category_id = '10000000-0000-0000-0000-000000000001';

-- All Burgers -> Burger Size, Make It a Meal, Sauce
INSERT INTO public.item_modifier_groups (menu_item_id, modifier_group_id, sort_order)
SELECT mi.id, mg.id, mg.sort_ord
FROM public.menu_items mi
CROSS JOIN (
    VALUES
        ('20000000-0000-0000-0000-000000000004'::UUID, 1),
        ('20000000-0000-0000-0000-000000000005'::UUID, 2),
        ('20000000-0000-0000-0000-000000000007'::UUID, 3)
) AS mg(id, sort_ord)
WHERE mi.category_id = '10000000-0000-0000-0000-000000000002';

-- All Kebabs -> Salad, Sauce
INSERT INTO public.item_modifier_groups (menu_item_id, modifier_group_id, sort_order)
SELECT mi.id, mg.id, mg.sort_ord
FROM public.menu_items mi
CROSS JOIN (
    VALUES
        ('20000000-0000-0000-0000-000000000006'::UUID, 1),
        ('20000000-0000-0000-0000-000000000007'::UUID, 2)
) AS mg(id, sort_ord)
WHERE mi.category_id = '10000000-0000-0000-0000-000000000003';

-- Solo Pizza Deal -> Choose Your Drink
INSERT INTO public.item_modifier_groups (menu_item_id, modifier_group_id, sort_order) VALUES
    ('40000000-0000-0000-0000-000000000051', '20000000-0000-0000-0000-000000000008', 1);
