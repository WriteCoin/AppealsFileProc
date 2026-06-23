using Bogus;
using CsvHelper;
using System.Globalization;
using System.Text;

public class HelpdeskTicket
{
    public string Description { get; set; }
    public string Title { get; set; }
    public string Criticality { get; set; }
    public string Category {get; set; }
    public DateTime CreatedDate { get; set; }
    public string Comment { get; set; }
    public string Client { get; set; }
    public string Executor { get; set; }
    public string Status { get; set; }
    public DateTime? ClosedDate { get; set; }
    public string Screenshot { get; set; }

    public double? ProcessingHours 
    { 
        get
        {
            if (ClosedDate.HasValue && Status == "Закрыто")
            {
                return (ClosedDate.Value - CreatedDate).TotalHours;
            }
            return null;
        }
    }
}

internal class Program
{
    // Варианты значений
    private static readonly string[] Categories = 
    [
        "Проблемы с доступом",
        "Сбой программы", 
        "Ошибка данных",
        "Вопрос функциональности",
        "Запрос на улучшение",
        "Проблемы с производительностью",
        "Ошибка авторизации",
        "Проблема с интеграцией",
        "Сетевые проблемы",
        "Аппаратная неисправность"
    ];
    private static string InputFileName = "input.csv";
    private static string OutputFilename = "output.csv";
    // Веса для категорий (сумма должна быть = 1.0)
    private static readonly double[] CategoryWeights = 
    [
        0.20,  // Проблемы с доступом
        0.15,  // Сбой программы
        0.15,  // Ошибка данных
        0.15,  // Вопрос функциональности
        0.10,  // Запрос на улучшение
        0.10,  // Проблемы с производительностью
        0.05,  // Ошибка авторизации
        0.04,  // Проблема с интеграцией
        0.03,  // Сетевые проблемы
        0.03   // Аппаратная неисправность
    ];
    private static readonly double[] StatusWeights = 
        [0.15, 0.15, 0.25, 0.10, 0.10, 0.25];
    private static string[] Statuses = ["Создано", "Назначено", "В работе", "Решено", "Проверено", "Закрыто"];
    private static string[] Criticalities = ["Низкая", "Средняя", "Высокая", "Критическая"];
    private static string[] Executors = ["Иванов И.И.", "Петрова А.В.", "Сидоров К.П.", "Смирнова Е.Н.", 
         "Козлов Д.М.", "Морозова О.В.", "Новиков А.С.", "Федорова М.И."];
    private static readonly string[] Clients = 
        ["ООО ТехноСервис", "АО Ромашка", "ИП Иванов", "ЗАО Пример", 
         "ООО ГлобалТех", "Альфа-Интеграция", "Бета-Системс", "Гамма-Софт",
         "Омега-Тех", "Дельта-Про"];
    public static List<HelpdeskTicket> GenerateTickets(int appealsCount)
    {
        // Настройка Faker (Bogus) для русского языка
        var faker = new Faker("ru");
        var tickets = new List<HelpdeskTicket>(appealsCount);

        // // Веса для категорий (распределение вероятностей)
        // var categoryWeights = new Dictionary<string, double>
        // {
        //     ["Проблемы с доступом"] = 0.20,
        //     ["Сбой программы"] = 0.15,
        //     ["Ошибка данных"] = 0.15,
        //     ["Вопрос функциональности"] = 0.15,
        //     ["Запрос на улучшение"] = 0.10,
        //     ["Проблемы с производительностью"] = 0.10,
        //     ["Ошибка авторизации"] = 0.05,
        //     ["Проблема с интеграцией"] = 0.04,
        //     ["Сетевые проблемы"] = 0.03,
        //     ["Аппаратная неисправность"] = 0.03
        // };

        // // Веса для статусов
        // var statusWeights = new Dictionary<string, double>
        // {
        //     ["Создано"] = 0.15,
        //     ["Назначено"] = 0.15,
        //     ["В работе"] = 0.25,
        //     ["Решено"] = 0.10,
        //     ["Проверено"] = 0.10,
        //     ["Закрыто"] = 0.25
        // };

        for (int i = 1; i <= appealsCount; i++)
        {
            var created = faker.Date.Between(
                DateTime.Now.AddDays(-60), 
                DateTime.Now);
            
            // ===== ПРАВИЛЬНЫЙ ВЫБОР С ВЕСАМИ =====
            // Используем ручной метод с весами
            var category = PickWeightedRandom(Categories, CategoryWeights, faker);
            var status = PickWeightedRandom(Statuses, StatusWeights, faker);
            
            var criticality = faker.PickRandom(Criticalities);
            
            DateTime? closed = null;
            if (status == "Закрыто" && faker.Random.Bool(0.4f))
            {
                var hoursMultiplier = criticality switch
                {
                    "Низкая" => 1.0,
                    "Средняя" => 2.0,
                    "Высокая" => 3.5,
                    "Критическая" => 5.0,
                    _ => 2.0
                };
                
                var processingHours = faker.Random.Double(1, 72) * hoursMultiplier;
                closed = created.AddHours(processingHours);
            }
            
            var ticket = new HelpdeskTicket
            {
                Title = $"Обращение #{i}: {faker.Lorem.Sentence(3).TrimEnd('.')}",
                Category = category,  // ← ЗАПОЛНЯЕМ КАТЕГОРИЮ
                Client = faker.PickRandom(Clients),
                Criticality = criticality,
                CreatedDate = created,
                Comment = faker.Lorem.Sentence(faker.Random.Int(2, 5)),
                Description = faker.Lorem.Paragraphs(faker.Random.Int(1, 3)),
                Executor = faker.Random.Bool(0.3f) ? "" : faker.PickRandom(Executors),
                Status = status,
                ClosedDate = closed,
                Screenshot = faker.Random.Bool(0.4f) ? $"screenshot_{i}.png" : ""
            };
            
            tickets.Add(ticket);
        }
        
        return tickets;
    }

    // Метод для выбора случайного элемента с весами
    private static T PickWeightedRandom<T>(T[] items, double[] weights, Faker faker)
    {
        if (items.Length == 0)
            throw new ArgumentException("Items array cannot be empty");
        
        if (items.Length != weights.Length)
            throw new ArgumentException("Items and weights must have same length");
        
        // Нормализуем веса (на случай, если сумма не равна 1)
        var totalWeight = weights.Sum();
        if (totalWeight <= 0)
            throw new ArgumentException("Total weight must be greater than 0");
        
        var normalizedWeights = weights.Select(w => w / totalWeight).ToArray();
        
        // Выбираем случайное значение от 0 до 1
        var randomValue = faker.Random.Double(0, 1);
        var cumulative = 0.0;
        
        for (int i = 0; i < items.Length; i++)
        {
            cumulative += normalizedWeights[i];
            if (randomValue <= cumulative)
                return items[i];
        }
        
        // На случай, если из-за округления ничего не выбрано
        return items[^1];
    }

    private static void SaveToCsv(List<HelpdeskTicket> tickets, string filename)
    {
        try
        {
            using var writer = new StreamWriter(filename, false, Encoding.UTF8);
            using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);
            
            csv.WriteRecords(tickets);
            
            Console.WriteLine($"✅ CSV-файл сохранён: {filename}");
            Console.WriteLine($"   Размер: {new FileInfo(filename).Length / 1024.0:F1} KB");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Ошибка при сохранении CSV: {ex.Message}");
            SaveToCsvManual(tickets, filename);
        }
    }

    private static void SaveToCsvManual(List<HelpdeskTicket> tickets, string filename)
    {
        Console.WriteLine("Использую ручную запись CSV...");
        
        var sb = new StringBuilder();
        
        // Заголовки с категорией
        sb.AppendLine("Title,Category,Client,Criticality,CreatedDate,Comment,Description,Executor,Status,ClosedDate,Screenshot,ProcessingHours");
        
        foreach (var t in tickets)
        {
            var fields = new[]
            {
                $"\"{t.Title.Replace("\"", "\"\"")}\"",
                $"\"{t.Category.Replace("\"", "\"\"")}\"",
                $"\"{t.Client.Replace("\"", "\"\"")}\"",
                $"\"{t.Criticality}\"",
                t.CreatedDate.ToString("yyyy-MM-dd HH:mm:ss"),
                $"\"{t.Comment.Replace("\"", "\"\"")}\"",
                $"\"{t.Description.Replace("\"", "\"\"")}\"",
                $"\"{t.Executor}\"",
                $"\"{t.Status}\"",
                t.ClosedDate?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
                $"\"{t.Screenshot}\"",
                t.ProcessingHours?.ToString("F2") ?? ""
            };
            
            sb.AppendLine(string.Join(",", fields));
        }
        
        File.WriteAllText(filename, sb.ToString(), Encoding.UTF8);
        Console.WriteLine($"✅ CSV-файл сохранён (ручной метод): {filename}");
    }

    static List<HelpdeskTicket> LoadFromCsv(string filename)
    {
        using var reader = new StreamReader(filename, Encoding.UTF8);
        using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);
        return csv.GetRecords<HelpdeskTicket>().ToList();
    }

    private static void ShowStatistics(List<HelpdeskTicket> tickets)
    {
        Console.WriteLine("\n📊 СТАТИСТИКА СГЕНЕРИРОВАННЫХ ДАННЫХ");
        Console.WriteLine(new string('=', 60));
        
        // Статистика по категориям
        Console.WriteLine("\n📁 Распределение по категориям:");
        var categoryStats = tickets.GroupBy(t => t.Category)
                                   .Select(g => new { Category = g.Key, Count = g.Count() })
                                   .OrderByDescending(x => x.Count);
        
        foreach (var stat in categoryStats)
        {
            var percent = stat.Count * 100.0 / tickets.Count;
            var bar = new string('█', (int)(percent / 2));
            Console.WriteLine($"  {stat.Category,-30}: {stat.Count,4} ({percent,5:F1}%) {bar}");
        }
        
        // Статистика по статусам
        Console.WriteLine("\n📈 Распределение по статусам:");
        var statusStats = tickets.GroupBy(t => t.Status)
                                 .Select(g => new { Status = g.Key, Count = g.Count() })
                                 .OrderByDescending(x => x.Count);
        
        foreach (var stat in statusStats)
        {
            var percent = stat.Count * 100.0 / tickets.Count;
            var bar = new string('█', (int)(percent / 2));
            Console.WriteLine($"  {stat.Status,-12}: {stat.Count,4} ({percent,5:F1}%) {bar}");
        }
        
        // Статистика по критичности
        Console.WriteLine("\n🎯 Распределение по критичности:");
        var critStats = tickets.GroupBy(t => t.Criticality)
                               .Select(g => new { Criticality = g.Key, Count = g.Count() })
                               .OrderBy(x => x.Criticality);
        
        foreach (var stat in critStats)
        {
            var percent = stat.Count * 100.0 / tickets.Count;
            Console.WriteLine($"  {stat.Criticality,-12}: {stat.Count,4} ({percent,5:F1}%)");
        }
        
        // Кросс-статистика: категория × статус
        Console.WriteLine("\n🔄 Категории по статусам (Топ-3 категории):");
        var topCategories = categoryStats.Take(3).Select(x => x.Category).ToList();
        
        foreach (var category in topCategories)
        {
            Console.WriteLine($"\n  {category}:");
            var statusInCategory = tickets.Where(t => t.Category == category)
                                          .GroupBy(t => t.Status)
                                          .Select(g => new { Status = g.Key, Count = g.Count() })
                                          .OrderByDescending(x => x.Count);
            
            foreach (var stat in statusInCategory)
            {
                var percent = stat.Count * 100.0 / tickets.Count(t => t.Category == category);
                Console.WriteLine($"    {stat.Status,-12}: {stat.Count,3} ({percent,5:F1}%)");
            }
        }
        
        // // Время обработки закрытых заявок
        // var closedTickets = tickets.Where(t => t.Status == "Закрыто" && t.ProcessingHours.HasValue).ToList();
        // if (closedTickets.Any())
        // {
        //     var avgHours = closedTickets.Average(t => t.ProcessingHours!.Value);
        //     var minHours = closedTickets.Min(t => t.ProcessingHours!.Value);
        //     var maxHours = closedTickets.Max(t => t.ProcessingHours!.Value);
        //     var medianHours = closedTickets.Select(t => t.ProcessingHours!.Value)
        //                                   .OrderBy(h => h)
        //                                   .Skip(closedTickets.Count / 2)
        //                                   .First();
            
        //     Console.WriteLine($"\n⏱️  Время обработки закрытых заявок ({closedTickets.Count} шт.):");
        //     Console.WriteLine($"  Среднее: {avgHours:F1} часов");
        //     Console.WriteLine($"  Медиана: {medianHours:F1} часов");
        //     Console.WriteLine($"  Минимум: {minHours:F1} часов");
        //     Console.WriteLine($"  Максимум: {maxHours:F1} часов");
        // }
        
        // Общая информация
        Console.WriteLine($"\n📌 Общая информация:");
        Console.WriteLine($"  Всего обращений: {tickets.Count:N0}");
        Console.WriteLine($"  Уникальных категорий: {tickets.Select(t => t.Category).Distinct().Count()}");
        Console.WriteLine($"  С исполнителем: {tickets.Count(t => !string.IsNullOrEmpty(t.Executor))}");
        Console.WriteLine($"  Со скриншотом: {tickets.Count(t => !string.IsNullOrEmpty(t.Screenshot))}");
        Console.WriteLine($"  Закрыто: {tickets.Count(t => t.Status == "Закрыто")}");
    }

    private static void Main(string[] args)
    {
        // Console.WriteLine("=== Генератор тестовых данных для техподдержки ===\n");
        
        // int count = args.Length > 0 && int.TryParse(args[0], out int parsed) && parsed > 0 
        //     ? parsed 
        //     : 1000;

        // Console.WriteLine($"Генерация {count:N0} обращений с категориями...\n");

        // var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        // var tickets = GenerateTickets(count);
        // stopwatch.Stop();

        // Console.WriteLine($"✅ Сгенерировано {tickets.Count:N0} обращений за {stopwatch.ElapsedMilliseconds} мс");
        
        // SaveToCsv(tickets, "helpdesk_tickets.csv");

        var readStopwatch = System.Diagnostics.Stopwatch.StartNew();
        var tickets = LoadFromCsv("helpdesk_tickets.csv");
        readStopwatch.Stop();

        Console.WriteLine($"Загружено {tickets.Count} записей");
        Console.WriteLine($"Чтение файла: {readStopwatch.ElapsedMilliseconds} мс");

        var analyzeStopwatch = System.Diagnostics.Stopwatch.StartNew();
        ShowStatistics(tickets);
        analyzeStopwatch.Stop();

        Console.WriteLine($"\n{new string('=', 60)}");
        Console.WriteLine($"Время выполнения:");
        Console.WriteLine($"  - Чтение: {readStopwatch.ElapsedMilliseconds} мс");
        Console.WriteLine($"  - Анализ: {analyzeStopwatch.ElapsedMilliseconds} мс");
        
        Console.WriteLine("\nНажмите любую клавишу для выхода...");
        Console.ReadKey();
    }
}