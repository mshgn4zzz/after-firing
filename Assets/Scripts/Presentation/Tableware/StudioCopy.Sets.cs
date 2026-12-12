using AfterFiring.Application;

namespace AfterFiring.Presentation
{
    public partial class StudioCopy
    {
        private readonly string[] _sets =
        {
            "Лимонный сад", "Морское перо", "Две вишни", "Лепестки",
            "Белый парус", "Полдень", "Четыре времени дня", "Не разлей море",
            "Линия льда", "Два вкуса", "Маленький поплавок", "Круги на воде",
            "Лайм и соль", "Перелив", "Тонкая полоска", "Под одним углом",
            "Мёд", "Вафли", "Черешня", "Эскимо",
            "Череда сосулек", "Торт", "Капля росы", "Сливки пополам",
            "Светлая ветка", "Тень решётки", "Гребень", "Соль и перец",
            "Большой палец", "Лист на просвет", "Выворотка", "Два резца",
            "Стая", "Мостки", "Буйки", "Маяк",
            "Встречное течение", "Хвост кита", "Нырок", "Рыбная карта",
            "Прожилки", "Шишка", "Виноград", "Травяной валик",
            "Отпечаток ладони", "Водяная лилия", "Одна кисть", "Сухая кисть",
            "Смытый угол", "Золотая трещина", "Чужая долька", "Пёстрая спираль",
            "Дорожка из плиток", "Фонтан", "Под слоем пыли", "Ещё одна жизнь",
            "Переход", "Два солнца", "Серебряная дорожка", "Матовое стекло",
            "Сумерки", "Огни на воде", "Лунное пятно", "Палитра сумерек",
            "Парные вазы", "Волнистый край", "Птица", "Вкладка",
            "Широкое плечо", "Песочные часы", "Блюдо-ракушка", "Силуэт маяка",
            "Возвращение", "Одна ветка", "Окно", "Вода и камень",
            "Скрытая картинка", "Вид сверху", "Авторская серия", "Обратная сторона"
        };

        private readonly string[] _englishSets =
        {
            "Lemon Garden", "Sea Feather", "Cherry Pair", "Petals",
            "White Sail", "High Noon", "Times of Day", "Keep the Tide",
            "Ice Line", "Two Flavours", "Little Float", "Ripples",
            "Lime & Salt", "Pour", "Pinstripe", "At an Angle",
            "Honey", "Waffles", "Sweet Cherries", "Ice Pop",
            "Icicles", "Layer Cake", "Dewdrop", "Half & Half",
            "Olive Branch", "Lattice", "Comb", "Salt & Pepper",
            "Thumbprint", "Backlit Leaf", "In Reverse", "Two Blades",
            "Shoal", "Jetty", "Buoys", "Lighthouse",
            "Opposing Tides", "Whale Tail", "Dive", "Chart the Sea",
            "Veins", "Pinecone", "Grapes", "Herb Roller",
            "Palm Print", "Water Lily", "One Sprig", "Dry Brush",
            "Faded Corner", "Gold Seam", "Stray Slice", "Mosaic Swirl",
            "Tile Path", "Fountain", "Beneath the Dust", "Second Life",
            "Colour Wash", "Two Suns", "Silver Path", "Frosted Glass",
            "Dusk", "Reflected Lights", "Moon Spot", "Dusk Palette",
            "Vase Pair", "Wavy Rim", "Bird", "Nesting Bowls",
            "Broad Shoulders", "Hourglass", "Scallop Dish", "Beacon",
            "Homecoming", "One Branch", "Window", "Water & Stone",
            "Hidden Picture", "From Above", "Artist's Mark", "On the Back"
        };

        private readonly string[] _pages =
        {
            "Терраса у моря", "Лимонадная", "Кондитерская", "Оливковый двор",
            "Рыбный причал", "Оранжерея", "Дворик с мозаикой", "Бар на закате",
            "Гончарный рынок", "Большой стол"
        };

        private readonly string[] _englishPages =
        {
            "Seaside Terrace", "Lemonade Stand", "Patisserie", "Olive Court",
            "Fishing Pier", "Glasshouse", "Mosaic Court", "Sunset Bar",
            "Pottery Market", "Grand Table"
        };

        public string GetSet(int set)
        {
            return Pick(_sets[set], _englishSets[set]);
        }

        public string GetCollection(int page)
        {
            return Pick(_pages[page], _englishPages[page]);
        }

        public string GetAlbumPage(StudioFrame frame)
        {
            int completed = 0;
            int total = 0;

            for (int i = 0; i < SetCatalogue.PerCollection; i++)
            {
                int set = frame.AlbumPage * SetCatalogue.PerCollection + i;
                completed += frame.Profile.CompletedDishes[set];
                total += frame.Catalogue.GetCount(set);
            }

            return Pick($"Заказы  {completed} / {total}", $"Orders  {completed} / {total}");
        }
    }
}
