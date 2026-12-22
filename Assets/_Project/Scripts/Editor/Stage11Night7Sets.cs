using UnityEngine;
using static Stage11Night7Builder;

// התפאורה של שלוש סצנות הפתיחה בליל 7. מטרים, הרצפה ב-y = 0, המצלמה תמיד מסתכלת לכיוון +Z.
// כל שורה היא פריט אחד עם מספרים מפורשים: כך אפשר לכוון סצנה בלי לחפש בקוד.
public static class Stage11Night7Sets
{
    // ---------- משרד: מאוחר, לבד, שולחן מבולגן. הטלפון מהבהב, הוא מציץ וחוזר למסך ----------

    internal static void Office(Transform t)
    {
        var floor = Flat("Vig_Carpet", 0.10f, 0.12f, 0.16f, 0.05f);
        var wall = Flat("Vig_OfficeWall", 0.16f, 0.19f, 0.25f, 0.1f);
        var frame = Flat("Vig_Frame", 0.04f, 0.045f, 0.06f, 0.4f);
        var sky = Glow("Vig_NightSky", 0.035f, 0.06f, 0.14f, 1f);
        var city = Glow("Vig_CityLight", 1f, 0.72f, 0.38f, 2.2f);
        var cityBlue = Glow("Vig_CityBlue", 0.45f, 0.7f, 1f, 1.8f);
        var paper = Flat("Vig_Paper", 0.82f, 0.82f, 0.78f, 0.1f);
        var folder = Flat("Vig_Folder", 0.55f, 0.16f, 0.12f, 0.2f);
        var folderBlue = Flat("Vig_FolderBlue", 0.12f, 0.22f, 0.45f, 0.2f);
        var mug = Flat("Vig_Mug", 0.75f, 0.73f, 0.68f, 0.6f);
        var coffee = Flat("Vig_Coffee", 0.10f, 0.05f, 0.03f, 0.8f);
        var screen = Glow("Vig_Screen", 0.55f, 0.78f, 1f, 0.9f);
        var phone = Flat("Vig_Phone", 0.02f, 0.02f, 0.025f, 0.8f);
        var phoneOn = Glow("Vig_PhoneOn", 0.65f, 1f, 0.75f, 3f);

        Cube(t, "Floor", 0.5f, -0.05f, 2f, 16f, 0.1f, 9f, floor);
        Cube(t, "WallLow", 0.5f, 0.4f, 5f, 16f, 0.8f, 0.2f, wall);
        Cube(t, "WallHigh", 0.5f, 3.5f, 5f, 16f, 1.4f, 0.2f, wall);
        Cube(t, "Night", 0.5f, 1.8f, 7f, 20f, 3f, 0.1f, sky);
        Cube(t, "Mullion", -4.5f, 1.8f, 5f, 0.1f, 2f, 0.12f, frame);
        Cube(t, "Mullion", -2.7f, 1.8f, 5f, 0.1f, 2f, 0.12f, frame);
        Cube(t, "Mullion", -0.9f, 1.8f, 5f, 0.1f, 2f, 0.12f, frame);
        Cube(t, "Mullion", 0.9f, 1.8f, 5f, 0.1f, 2f, 0.12f, frame);
        Cube(t, "Mullion", 2.7f, 1.8f, 5f, 0.1f, 2f, 0.12f, frame);
        Cube(t, "Mullion", 4.5f, 1.8f, 5f, 0.1f, 2f, 0.12f, frame);
        Cube(t, "City", -3.9f, 1.25f, 6.9f, 0.10f, 0.14f, 0.05f, city);
        Cube(t, "City", -3.6f, 1.75f, 6.9f, 0.10f, 0.14f, 0.05f, city);
        Cube(t, "City", -3.2f, 1.45f, 6.9f, 0.10f, 0.14f, 0.05f, cityBlue);
        Cube(t, "City", -2.3f, 2.05f, 6.9f, 0.10f, 0.14f, 0.05f, city);
        Cube(t, "City", -1.9f, 1.35f, 6.9f, 0.10f, 0.14f, 0.05f, city);
        Cube(t, "City", -1.6f, 1.65f, 6.9f, 0.10f, 0.14f, 0.05f, city);
        Cube(t, "City", -0.3f, 1.95f, 6.9f, 0.10f, 0.14f, 0.05f, cityBlue);
        Cube(t, "City", 0.2f, 1.45f, 6.9f, 0.10f, 0.14f, 0.05f, city);
        Cube(t, "City", 0.5f, 2.25f, 6.9f, 0.10f, 0.14f, 0.05f, city);
        Cube(t, "City", 1.5f, 1.55f, 6.9f, 0.10f, 0.14f, 0.05f, city);
        Cube(t, "City", 1.8f, 1.95f, 6.9f, 0.10f, 0.14f, 0.05f, cityBlue);
        Cube(t, "City", 2.3f, 1.35f, 6.9f, 0.10f, 0.14f, 0.05f, city);
        Cube(t, "City", 3.4f, 1.85f, 6.9f, 0.10f, 0.14f, 0.05f, city);
        Cube(t, "City", 3.8f, 1.45f, 6.9f, 0.10f, 0.14f, 0.05f, city);
        Cube(t, "ClockBox", 1.75f, 2.30f, 4.88f, 0.95f, 0.36f, 0.06f, frame);
        Label(t, "Clock", "21:47", 1.75f, 2.30f, 4.84f, 0.30f, 1f, 0.22f, 0.16f);

        // שאר המשרד: כולם הלכו
        Put(t, "Furniture/desk", -2.4f, 0f, 3.0f, 0f, 1.6f, 0.74f, 0.75f);
        Put(t, "Furniture/computerScreen", -2.4f, 0.74f, 3.1f, 0f, 0.55f, 0.42f, 0.18f);
        Put(t, "Furniture/chairDesk", -2.3f, 0f, 2.3f, 160f, 0.6f, 1.0f, 0.6f);
        Put(t, "Furniture/desk", 1.9f, 0f, 3.2f, 0f, 1.6f, 0.74f, 0.75f);
        Put(t, "Furniture/computerScreen", 1.9f, 0.74f, 3.3f, 0f, 0.55f, 0.42f, 0.18f);
        Put(t, "Furniture/chairDesk", 1.7f, 0f, 2.5f, 200f, 0.6f, 1.0f, 0.6f);
        Put(t, "Furniture/pottedPlant", 3.4f, 0f, 4.2f, 0f, 0.6f, 1.3f, 0.6f);

        // השולחן שלו. הוא יושב משמאל ופונה ימינה (+X)
        Put(t, "Furniture/desk", 0.45f, 0f, 0f, 90f, 1.7f, 0.74f, 0.8f);
        Put(t, "Furniture/chairDesk", -0.32f, 0f, 0f, 270f, 0.62f, 1.0f, 0.62f);
        Put(t, "Furniture/computerScreen", 0.62f, 0.74f, 0.02f, 90f, 0.62f, 0.46f, 0.2f);
        Cube(t, "ScreenGlow", 0.545f, 1.0f, 0.02f, 0.01f, 0.30f, 0.52f, screen);
        Put(t, "Furniture/computerKeyboard", 0.24f, 0.74f, 0.02f, 90f, 0.42f, 0.03f, 0.15f);
        Put(t, "Furniture/lampRoundTable", 0.62f, 0.74f, 0.66f, 0f, 0.26f, 0.44f, 0.26f);
        Cube(t, "Papers", 0.62f, 0.775f, -0.42f, 0.22f, 0.07f, 0.30f, paper, 8f);
        Cube(t, "Papers", 0.60f, 0.825f, -0.43f, 0.22f, 0.03f, 0.30f, folder, -6f);
        Cube(t, "Papers", 0.63f, 0.865f, -0.41f, 0.22f, 0.05f, 0.30f, paper, 14f);
        Cube(t, "Papers", 0.61f, 0.905f, -0.42f, 0.23f, 0.03f, 0.31f, folderBlue, 3f);
        Cube(t, "Sheet", 0.27f, 0.745f, 0.40f, 0.21f, 0.004f, 0.29f, paper, 25f);
        Cube(t, "Sheet", 0.36f, 0.750f, 0.50f, 0.21f, 0.004f, 0.29f, paper, -14f);
        Cube(t, "Sheet", 0.20f, 0.745f, -0.66f, 0.21f, 0.004f, 0.29f, paper, 40f);
        Cyl(t, "Mug", 0.36f, 0.795f, -0.24f, 0.085f, 0.11f, mug);
        Cyl(t, "Coffee", 0.36f, 0.848f, -0.24f, 0.07f, 0.01f, coffee);
        Cyl(t, "Cup", 0.34f, 0.80f, -0.70f, 0.08f, 0.12f, paper);
        Cyl(t, "Cup", 0.43f, 0.80f, -0.74f, 0.08f, 0.12f, paper);
        Cube(t, "Phone", 0.16f, 0.747f, -0.42f, 0.15f, 0.012f, 0.075f, phone, 12f);
        Cube(t, "PhoneOn", 0.16f, 0.755f, -0.42f, 0.135f, 0.004f, 0.064f, phoneOn, 12f);
        Put(t, "Furniture/trashcan", -0.15f, 0f, -0.95f, 0f, 0.3f, 0.36f, 0.3f);
        Ball(t, "Crumpled", 0.12f, 0.04f, -1.0f, 0.09f, 0.08f, 0.09f, paper);
        Ball(t, "Crumpled", -0.42f, 0.04f, -0.92f, 0.09f, 0.08f, 0.09f, paper);

        Lamp(t, "ScreenLight", 0.22f, 1.20f, 0.02f, 0.62f, 0.8f, 1f, 1.1f, 3f);
        Lamp(t, "DeskLight", 0.40f, 1.18f, 0.60f, 1f, 0.70f, 0.38f, 0.6f, 3.2f);
        Lamp(t, "WindowLight", -1.4f, 2.4f, 2.6f, 0.30f, 0.45f, 0.9f, 3f, 8f);
        Lamp(t, "RimLight", -1.5f, 1.9f, 0.9f, 0.35f, 0.5f, 1f, 1.6f, 4f);
        Lamp(t, "PhoneLight", 0.10f, 0.95f, -0.42f, 0.6f, 1f, 0.75f, 0.35f, 1.4f);

        Point(t, "Seat", -0.32f, 0.50f, 0f, 0f, 90f, 0f);
        Point(t, "HandL", 0.20f, 0.795f, 0.12f, 6f, 90f, 0f);
        Point(t, "HandR", 0.20f, 0.795f, -0.09f, 6f, 90f, 0f);
        Point(t, "FootL", 0.02f, 0f, 0.13f, 0f, 90f, 0f);
        Point(t, "FootR", 0.10f, 0f, -0.13f, 0f, 90f, 0f);
        Point(t, "Look", 0.55f, 1.0f, 0f, 0f, 0f, 0f);
        Point(t, "LookScreen", 0.55f, 1.0f, 0f, 0f, 0f, 0f);
        Point(t, "LookPhone", 0.18f, 0.76f, -0.42f, 0f, 0f, 0f);
        Point(t, "Focus", -0.15f, 1.2f, 0f, 0f, 0f, 0f);
        Point(t, "Actor", -0.32f, 0f, 0f, 0f, 90f, 0f);

        Shot(t, 0.10f, 1.34f, -3.4f, 0.12f, 1.22f, -2.45f, 0.14f, 1.02f, 0f, 0.08f, 1.03f, 0f, 32f);
    }

    // ---------- בר: "רק כוס אחת", ובחזית ארבע כוסות ריקות ----------

    internal static void Bar(Transform t)
    {
        var floor = Flat("Vig_BarFloor", 0.10f, 0.06f, 0.045f, 0.5f);
        var wall = Flat("Vig_BarWall", 0.15f, 0.06f, 0.06f, 0.15f);
        var wood = Flat("Vig_BarWood", 0.24f, 0.11f, 0.05f, 0.65f);
        var top = Flat("Vig_BarTop", 0.13f, 0.055f, 0.03f, 0.88f);
        var brass = Flat("Vig_Brass", 0.65f, 0.42f, 0.14f, 0.75f);
        var glass = Glass("Vig_Glass", 0.92f, 0.95f, 1f, 0.38f);
        var whisky = Glow("Vig_Whisky", 1f, 0.45f, 0.08f, 0.9f);
        var bulb = Glow("Vig_Bulb", 1f, 0.72f, 0.36f, 5f);
        var shade = Flat("Vig_Shade", 0.05f, 0.05f, 0.05f, 0.4f);
        var backlight = Glow("Vig_ShelfLight", 0.9f, 0.42f, 0.14f, 0.45f);
        var amber = Glow("Vig_BottleAmber", 0.22f, 0.07f, 0.015f, 0.12f);
        var green = Glow("Vig_BottleGreen", 0.05f, 0.26f, 0.10f, 0.35f);
        var clear = Glow("Vig_BottleBlue", 0.16f, 0.28f, 0.42f, 0.35f);
        var pink = Glow("Vig_NeonPink", 1f, 0.12f, 0.42f, 4f);
        var cyan = Glow("Vig_NeonCyan", 0.1f, 0.85f, 1f, 3.5f);

        Cube(t, "Floor", 0f, -0.05f, 2f, 9f, 0.1f, 9f, floor);
        Cube(t, "WallBack", 0f, 1.8f, 6f, 9f, 3.6f, 0.2f, wall);
        Cube(t, "WallRight", 2.75f, 1.8f, 2f, 0.2f, 3.6f, 9f, wall);
        Cube(t, "WallLeft", -3.6f, 1.8f, 2f, 0.2f, 3.6f, 9f, wall);
        Cube(t, "Counter", 0.72f, 0.51f, 1.0f, 0.55f, 1.02f, 8f, wood);
        Cube(t, "CounterTop", 0.68f, 1.05f, 1.0f, 0.76f, 0.06f, 8f, top);
        Cyl(t, "FootRail", 0.36f, 0.22f, 1.3f, 0.05f, 0.05f, brass);

        // המדפים מאחורי הבר, על הקיר הימני ועל הקיר שמולנו
        Cube(t, "ShelfGlow", 1.5f, 1.55f, 5.87f, 2.0f, 1.2f, 0.04f, backlight);
        Cube(t, "Shelf", 1.5f, 1.2f, 5.72f, 2.1f, 0.05f, 0.28f, wood);
        Cube(t, "Shelf", 1.5f, 1.72f, 5.72f, 2.1f, 0.05f, 0.28f, wood);
        Cyl(t, "Bottle", 0.70f, 1.38f, 5.70f, 0.09f, 0.32f, amber);
        Cyl(t, "Bottle", 0.92f, 1.36f, 5.70f, 0.10f, 0.28f, green);
        Cyl(t, "Bottle", 1.13f, 1.40f, 5.70f, 0.09f, 0.35f, clear);
        Cyl(t, "Bottle", 1.35f, 1.37f, 5.70f, 0.11f, 0.30f, amber);
        Cyl(t, "Bottle", 1.58f, 1.39f, 5.70f, 0.09f, 0.34f, green);
        Cyl(t, "Bottle", 1.80f, 1.36f, 5.70f, 0.10f, 0.28f, amber);
        Cyl(t, "Bottle", 0.78f, 1.90f, 5.70f, 0.10f, 0.32f, clear);
        Cyl(t, "Bottle", 1.02f, 1.91f, 5.70f, 0.09f, 0.34f, amber);
        Cyl(t, "Bottle", 1.27f, 1.89f, 5.70f, 0.10f, 0.30f, amber);
        Cyl(t, "Bottle", 1.50f, 1.91f, 5.70f, 0.09f, 0.34f, green);
        Cyl(t, "Bottle", 1.74f, 1.90f, 5.70f, 0.10f, 0.32f, clear);
        Cube(t, "Neon", -1.6f, 2.35f, 5.86f, 1.5f, 0.05f, 0.05f, pink);
        Cube(t, "Neon", -1.6f, 1.75f, 5.86f, 1.5f, 0.05f, 0.05f, pink);
        Cube(t, "Neon", -2.35f, 2.05f, 5.86f, 0.05f, 0.65f, 0.05f, pink);
        Cube(t, "Neon", -0.85f, 2.05f, 5.86f, 0.05f, 0.65f, 0.05f, pink);
        Label(t, "Open", "OPEN LATE", -1.6f, 2.05f, 5.84f, 0.145f, 0.35f, 0.95f, 1f);

        // מנורות תלויות מעל הדלפק
        Cyl(t, "Shade", 0.68f, 2.10f, 0.9f, 0.26f, 0.16f, shade);
        Ball(t, "Bulb", 0.68f, 2.01f, 0.9f, 0.11f, 0.11f, 0.11f, bulb);
        Cyl(t, "Cord", 0.68f, 2.90f, 0.9f, 0.015f, 1.5f, shade);
        Cyl(t, "Shade", 0.68f, 2.10f, 2.5f, 0.26f, 0.16f, shade);
        Ball(t, "Bulb", 0.68f, 2.01f, 2.5f, 0.11f, 0.11f, 0.11f, bulb);
        Cyl(t, "Cord", 0.68f, 2.90f, 2.5f, 0.015f, 1.5f, shade);
        Cyl(t, "Shade", 0.68f, 2.10f, 4.1f, 0.26f, 0.16f, shade);
        Ball(t, "Bulb", 0.68f, 2.01f, 4.1f, 0.11f, 0.11f, 0.11f, bulb);
        Cyl(t, "Cord", 0.68f, 2.90f, 4.1f, 0.015f, 1.5f, shade);

        // כבר שתה: ארבע ריקות בשורה, מהמצלמה אליו
        Cyl(t, "Empty", 0.50f, 1.135f, -0.42f, 0.085f, 0.11f, glass);
        Cyl(t, "Empty", 0.60f, 1.135f, -0.12f, 0.085f, 0.11f, glass);
        Cyl(t, "Empty", 0.49f, 1.135f, 0.18f, 0.085f, 0.11f, glass);
        Cyl(t, "Empty", 0.58f, 1.135f, 0.48f, 0.085f, 0.11f, glass);
        Cyl(t, "Dregs", 0.50f, 1.088f, -0.42f, 0.086f, 0.014f, whisky);
        Cyl(t, "Dregs", 0.60f, 1.088f, -0.12f, 0.086f, 0.014f, whisky);
        Cyl(t, "Dregs", 0.49f, 1.088f, 0.18f, 0.086f, 0.014f, whisky);
        Cyl(t, "Dregs", 0.58f, 1.088f, 0.48f, 0.086f, 0.014f, whisky);
        Cyl(t, "Bottle", 0.86f, 1.23f, 0.66f, 0.09f, 0.30f, amber);
        Cyl(t, "BottleNeck", 0.86f, 1.43f, 0.66f, 0.035f, 0.12f, amber);

        Put(t, "Furniture/stoolBar", -0.12f, 0f, 1.25f, 0f, 0.40f, 0.76f, 0.40f);
        Put(t, "Furniture/stoolBar", -0.12f, 0f, 2.45f, 0f, 0.40f, 0.76f, 0.40f);
        Put(t, "Furniture/stoolBar", -0.12f, 0f, 3.35f, 0f, 0.40f, 0.76f, 0.40f);
        Put(t, "Furniture/tableRound", -1.9f, 0f, 4.3f, 0f, 0.9f, 0.75f, 0.9f);

        Lamp(t, "PendantLight", 0.52f, 1.95f, 0.9f, 1f, 0.66f, 0.34f, 3.2f, 4f);
        Lamp(t, "PendantLight", 0.68f, 1.90f, 2.5f, 1f, 0.62f, 0.30f, 2.6f, 4f);
        Lamp(t, "PendantLight", 0.68f, 1.90f, 4.1f, 1f, 0.62f, 0.30f, 2.6f, 4f);
        Lamp(t, "NeonLight", -1.5f, 2.0f, 5.0f, 1f, 0.15f, 0.45f, 4f, 5f);
        Lamp(t, "FaceLight", 0.55f, 1.35f, 0.55f, 1f, 0.72f, 0.45f, 1.3f, 2.2f);
        Lamp(t, "RimLight", -1.1f, 1.9f, 2.0f, 1f, 0.22f, 0.45f, 1.6f, 3f);

        Point(t, "Focus", 0.02f, 1.45f, 1.2f, 0f, 0f, 0f);
        Point(t, "Actor", -0.12f, 0f, 1.25f, 0f, 90f, 0f);
        Point(t, "Seat", -0.12f, 0.76f, 1.25f, 0f, 90f, 0f);
        Point(t, "FootL", 0.24f, 0.24f, 1.37f, 10f, 90f, 0f);
        Point(t, "FootR", 0.24f, 0.24f, 1.13f, 10f, 90f, 0f);
        Point(t, "HandL", 0.40f, 1.105f, 1.45f, 0f, 75f, 0f);
        Point(t, "HandR", 0.42f, 1.145f, 1.06f, 0f, 80f, -90f);
        Point(t, "GlassDown", 0.42f, 1.145f, 1.06f, 0f, 80f, -90f);
        Point(t, "GlassMouth", 0.10f, 1.46f, 1.235f, -28f, 62f, -90f);
        Point(t, "GlassTilt", 0.085f, 1.50f, 1.235f, -58f, 62f, -90f);
        Point(t, "Look", 0.62f, 1.18f, 1.05f, 0f, 0f, 0f);
        Point(t, "LookGlass", 0.62f, 1.18f, 1.05f, 0f, 0f, 0f);
        Point(t, "LookUp", 1.6f, 1.78f, 1.25f, 0f, 0f, 0f);
        Point(t, "Waiter", 1.55f, 0f, 3.0f, 0f, 215f, 0f);
        Point(t, "GuestA", -2.2f, 0f, 4.9f, 0f, 140f, 0f);
        Point(t, "GuestB", -1.4f, 0f, 4.8f, 0f, 215f, 0f);

        Shot(t, 0.02f, 1.54f, -1.60f, 0.14f, 1.48f, -1.05f, 0.30f, 1.28f, 1.2f, 0.24f, 1.36f, 1.2f, 36f);
    }

    // ---------- מגרש החניה: גשם, הבר מאחור, והצל עומד לפני המכונית ----------

    internal static void CarPark(Transform t)
    {
        var ground = WetRoad();
        var brick = Flat("Vig_Brick", 0.26f, 0.15f, 0.13f, 0.3f);
        var dark = Flat("Vig_Dark", 0.03f, 0.03f, 0.035f, 0.4f);
        var door = Glow("Vig_DoorGlow", 1f, 0.55f, 0.22f, 1.6f);
        var window = Glow("Vig_BarWindow", 1f, 0.42f, 0.16f, 0.9f);
        var line = Flat("Vig_ParkLine", 0.55f, 0.55f, 0.52f, 0.7f);
        var pink = Glow("Vig_NeonPink", 1f, 0.12f, 0.42f, 4f);
        var bulb = Glow("Vig_StreetBulb", 1f, 0.76f, 0.46f, 6f);
        var post = Flat("Vig_Post", 0.06f, 0.065f, 0.075f, 0.5f);

        Ground(t, "Ground", 0f, 2f, 60f, 40f, ground);
        Cube(t, "Facade", 1f, 2.2f, 7.4f, 22f, 4.4f, 0.4f, brick);
        Cube(t, "Roofline", 1f, 4.5f, 7.35f, 22.2f, 0.25f, 0.6f, dark);
        Cube(t, "Door", 5.6f, 1.1f, 7.18f, 1.1f, 2.2f, 0.06f, door);
        Cube(t, "DoorFrame", 4.98f, 1.15f, 7.15f, 0.12f, 2.3f, 0.12f, dark);
        Cube(t, "DoorFrame", 6.22f, 1.15f, 7.15f, 0.12f, 2.3f, 0.12f, dark);
        Cube(t, "Window", -4.0f, 1.6f, 7.18f, 2.2f, 1.1f, 0.06f, window);
        Cube(t, "WindowBar", -4.0f, 1.6f, 7.13f, 0.07f, 1.1f, 0.06f, dark);
        Cube(t, "Window", 2.8f, 1.6f, 7.18f, 2.2f, 1.1f, 0.06f, window);
        Cube(t, "WindowBar", 2.8f, 1.6f, 7.13f, 0.07f, 1.1f, 0.06f, dark);
        Label(t, "Sign", "BAR", -0.6f, 3.0f, 7.08f, 1.15f, 1f, 0.20f, 0.50f);
        Cube(t, "SignLine", -0.6f, 2.42f, 7.12f, 2.4f, 0.06f, 0.05f, pink);
        Streak(t, "SignStreak", -0.6f, 0.012f, 6.9f, 2.6f, 5.5f, 1f, 0.15f, 0.42f, 0.55f);
        Streak(t, "DoorStreak", 5.6f, 0.012f, 6.9f, 1.3f, 4.5f, 1f, 0.55f, 0.22f, 0.5f);
        Streak(t, "WindowStreak", -4.0f, 0.012f, 6.9f, 2.0f, 3.6f, 1f, 0.42f, 0.16f, 0.3f);
        Streak(t, "WindowStreak", 2.8f, 0.012f, 6.9f, 2.0f, 3.6f, 1f, 0.42f, 0.16f, 0.3f);
        Cube(t, "ParkLine", -2.9f, 0.006f, 0f, 0.12f, 0.012f, 3.4f, line);
        Cube(t, "ParkLine", 2.9f, 0.006f, 0f, 0.12f, 0.012f, 3.4f, line);
        Cube(t, "ParkLine", 8.7f, 0.006f, 0f, 0.12f, 0.012f, 3.4f, line);
        Cyl(t, "Post", -3.9f, 2.9f, 2.9f, 0.13f, 5.8f, post);
        Cube(t, "Arm", -2.6f, 5.75f, 2.5f, 2.8f, 0.09f, 0.09f, post, 12f);
        Ball(t, "StreetBulb", -1.2f, 5.68f, 2.2f, 0.5f, 0.14f, 0.3f, bulb);
        Put(t, "Cars/van", 8.6f, 0f, 0.4f, 275f, 1.95f, 1.75f, 4.5f);

        SpotLight(t, "StreetLight", 0.2f, 5.6f, -1.2f, 90f, 0f, 104f, 1f, 0.76f, 0.46f, 90f, 12f);
        Lamp(t, "DoorLight", 5.4f, 1.7f, 6.2f, 1f, 0.55f, 0.25f, 7f, 6f);
        Lamp(t, "SignLight", -0.6f, 2.9f, 6.2f, 1f, 0.18f, 0.48f, 9f, 7f);
        Lamp(t, "FrontFill", 1.5f, 2.4f, -4.6f, 0.45f, 0.6f, 1f, 9f, 9f);

        // יוצא מהבר, עוקף את המכונית מאחור, ונעצר ליד דלת הנהג. המכונית פונה שמאלה
        Point(t, "Actor", 4.7f, 0f, 4.4f, 0f, 207f, 0f);
        Point(t, "Walk0", 4.7f, 0f, 4.4f, 0f, 207f, 0f);
        Point(t, "Walk1", 3.2f, 0f, 1.4f, 0f, 200f, 0f);
        Point(t, "Walk2", 2.5f, 0f, -1.3f, 0f, 225f, 0f);
        Point(t, "Walk3", 0.25f, 0f, -1.65f, 0f, 285f, 0f);
        Point(t, "AtDoor", 0.2f, 0f, -1.62f, 0f, 340f, 0f);
        Point(t, "ShadowAt", -4.7f, 0f, -0.35f, 0f, 86f, 0f);
        Point(t, "CarAt", 0f, 0f, 0f, 0f, 270f, 0f);

        Shot(t, 1.3f, 1.55f, -7.4f, -0.3f, 1.35f, -5.9f, 1.3f, 1.05f, 0.5f, -1.0f, 0.95f, -0.6f, 36f);
        Shot2(t, -8.3f, 1.25f, -1.35f, -7.7f, 1.25f, -1.25f, -2.2f, 1.0f, 0.15f, -2.2f, 1.0f, 0.1f, 34f);
    }
}
