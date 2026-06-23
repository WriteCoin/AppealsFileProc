using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;

namespace HelpdeskAnalyzer
{
    class Ticket
    {
        public string Title { get; set; }
        public string Category { get; set; }
        public string Client { get; set; }
        public string Priority { get; set; }
        public DateTime CreatedDate { get; set; }
        public string Comment { get; set; }
        public string Description { get; set; }
        public string Executor { get; set; }
        public string Status { get; set; }
        public DateTime? ClosedDate { get; set; }
        public string Screenshot { get; set; }
        public double? ProcessingHours { get; set; }
    }

    class Program
    {
        // static void Main(string[] args)
        // {
        //     Console.WriteLine("=== Анализ обращений в техподдержку (C#) ===\n");
            
        //     var stopwatch = Stopwatch.StartNew();
            
        //     // Чтение CSV
        //     var tickets = ReadCSV("helpdesk_tickets.csv");
            
        //     var readTime = stopwatch.Elapsed;
        //     Console.WriteLine($"Чтение файла: {readTime.TotalMilliseconds:F2} мс");
            
        //     // Анализ данных
        //     var analysisStopwatch = Stopwatch.StartNew();
        //     var results = AnalyzeTickets(tickets);
        //     var analyzeTime = analysisStopwatch.Elapsed;
            
        //     // Вывод результатов
        //     DisplayResults(results, tickets.Count);
            
        //     var totalTime = stopwatch.Elapsed;
        //     Console.WriteLine($"\n{'='.PadRight(60, '=')}");
        //     Console.WriteLine($"Общее время выполнения: {totalTime.TotalMilliseconds:F2} мс");
        //     Console.WriteLine($"  - Чтение: {readTime.TotalMilliseconds:F2} мс");
        //     Console.WriteLine($"  - Анализ: {analyzeTime.TotalMilliseconds:F2} мс");
        // }
        
        static List<Ticket> ReadCSV(string filename)
        {
            var tickets = new List<Ticket>();
            var lines = File.ReadAllLines(filename, System.Text.Encoding.UTF8);
            
            if (lines.Length == 0) return tickets;
            
            var header = lines[0].Split(',');
            
            for (int i = 1; i < lines.Length; i++)
            {
                var values = ParseCSVLine(lines[i]);
                if (values.Length < 12) continue;
                
                try
                {
                    var ticket = new Ticket
                    {
                        Title = values[0].Trim('"'),
                        Category = values[1].Trim('"'),
                        Client = values[2].Trim('"'),
                        Priority = values[3].Trim('"'),
                        CreatedDate = DateTime.Parse(values[4].Trim('"')),
                        Comment = values[5].Trim('"'),
                        Description = values[6].Trim('"'),
                        Executor = values[7].Trim('"'),
                        Status = values[8].Trim('"'),
                        ClosedDate = string.IsNullOrEmpty(values[9].Trim('"')) ? 
                                     (DateTime?)null : DateTime.Parse(values[9].Trim('"')),
                        Screenshot = values[10].Trim('"'),
                        ProcessingHours = string.IsNullOrEmpty(values[11].Trim('"')) ? 
                                         (double?)null : double.Parse(values[11].Trim('"'))
                    };
                    tickets.Add(ticket);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка в строке {i + 1}: {ex.Message}");
                }
            }
            
            return tickets;
        }
        
        static string[] ParseCSVLine(string line)
        {
            var result = new List<string>();
            bool inQuotes = false;
            var currentField = new System.Text.StringBuilder();
            
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(currentField.ToString());
                    currentField.Clear();
                }
                else
                {
                    currentField.Append(c);
                }
            }
            result.Add(currentField.ToString());
            
            return result.ToArray();
        }
        
        static AnalysisResults AnalyzeTickets(List<Ticket> tickets)
        {
            var results = new AnalysisResults();
            
            results.TotalTickets = tickets.Count;
            results.StatusCounts = tickets.GroupBy(t => t.Status)
                                          .ToDictionary(g => g.Key, g => g.Count());
            
            results.CategoryCounts = tickets.GroupBy(t => t.Category)
                                            .ToDictionary(g => g.Key, g => g.Count());
            
            // Подсчет закрытых заявок
            var closedTickets = tickets.Where(t => t.Status == "Закрыта").ToList();
            results.ClosedTicketsCount = closedTickets.Count;
            results.ClosedPercentage = (double)results.ClosedTicketsCount / results.TotalTickets * 100;
            
            // Расчет времени обработки для закрытых заявок
            var processingTimes = closedTickets
                .Where(t => t.ClosedDate.HasValue && t.CreatedDate != null)
                .Select(t => (t.ClosedDate.Value - t.CreatedDate).TotalHours)
                .ToList();
            
            if (processingTimes.Any())
            {
                results.AverageProcessingHours = processingTimes.Average();
                results.MinProcessingHours = processingTimes.Min();
                results.MaxProcessingHours = processingTimes.Max();
                results.MedianProcessingHours = CalculateMedian(processingTimes);
            }
            
            // Анализ по критичности
            results.PriorityStats = tickets.GroupBy(t => t.Priority)
                .Select(g => new PriorityStat
                {
                    Priority = g.Key,
                    Count = g.Count(),
                    ClosedCount = g.Count(t => t.Status == "Закрыта"),
                    AvgProcessingHours = g.Where(t => t.Status == "Закрыта" && t.ClosedDate.HasValue)
                                         .Select(t => (t.ClosedDate.Value - t.CreatedDate).TotalHours)
                                         .DefaultIfEmpty(0)
                                         .Average()
                }).ToList();
            
            return results;
        }
        
        static double CalculateMedian(List<double> numbers)
        {
            if (numbers.Count == 0) return 0;
            var sorted = numbers.OrderBy(n => n).ToList();
            int mid = sorted.Count / 2;
            return sorted.Count % 2 == 0 ? (sorted[mid - 1] + sorted[mid]) / 2 : sorted[mid];
        }
        
        static void DisplayResults(AnalysisResults results, int totalTickets)
        {
            Console.WriteLine($"\n📊 Статистика по обращениям:\n");
            Console.WriteLine($"Всего обращений: {results.TotalTickets:N0}");
            Console.WriteLine($"Закрытых заявок: {results.ClosedTicketsCount:N0} ({results.ClosedPercentage:F1}%)");
            
            Console.WriteLine($"\n📈 Распределение по статусам:");
            foreach (var status in results.StatusCounts.OrderByDescending(kv => kv.Value))
            {
                double percentage = (double)status.Value / totalTickets * 100;
                Console.WriteLine($"  {status.Key,-15}: {status.Value,4} ({percentage,5:F1}%)");
            }
            
            Console.WriteLine($"\n📁 Распределение по категориям (Топ-5):");
            foreach (var category in results.CategoryCounts.OrderByDescending(kv => kv.Value).Take(5))
            {
                double percentage = (double)category.Value / totalTickets * 100;
                Console.WriteLine($"  {category.Key,-25}: {category.Value,4} ({percentage,5:F1}%)");
            }
            
            Console.WriteLine($"\n⏱️  Время обработки закрытых заявок:");
            Console.WriteLine($"  Среднее: {results.AverageProcessingHours:F1} часов");
            Console.WriteLine($"  Медиана: {results.MedianProcessingHours:F1} часов");
            Console.WriteLine($"  Минимум: {results.MinProcessingHours:F1} часов");
            Console.WriteLine($"  Максимум: {results.MaxProcessingHours:F1} часов");
            
            Console.WriteLine($"\n🎯 Анализ по критичности:");
            foreach (var stat in results.PriorityStats.OrderBy(s => s.Priority))
            {
                Console.WriteLine($"  {stat.Priority,-12}: Всего: {stat.Count,3}, " +
                                 $"Закрыто: {stat.ClosedCount,3} ({stat.ClosedCount*100.0/stat.Count:F0}%), " +
                                 $"Ср. время: {stat.AvgProcessingHours:F1} ч");
            }
        }
    }
    
    class AnalysisResults
    {
        public int TotalTickets { get; set; }
        public Dictionary<string, int> StatusCounts { get; set; }
        public Dictionary<string, int> CategoryCounts { get; set; }
        public int ClosedTicketsCount { get; set; }
        public double ClosedPercentage { get; set; }
        public double AverageProcessingHours { get; set; }
        public double MinProcessingHours { get; set; }
        public double MaxProcessingHours { get; set; }
        public double MedianProcessingHours { get; set; }
        public List<PriorityStat> PriorityStats { get; set; }
    }
    
    class PriorityStat
    {
        public string Priority { get; set; }
        public int Count { get; set; }
        public int ClosedCount { get; set; }
        public double AvgProcessingHours { get; set; }
    }
}