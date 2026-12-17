using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace LinqAsyncGradesApp
{
  
    public record Student(string Name, string Group);

    public record Grade(string StudentName, string Subject, int Score);


    internal class Program
    {
        static List<Grade> _grades = new();

        static readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };

        static readonly List<Student> _students = new()
        {
            new("Олена Коваленко", "ПІ-21"),
            new("Іван Петренко", "ПІ-21"),
            new("Марія Бойко", "ПІ-21"),
            new("Олексій Ткаченко", "ПІ-22"),
            new("Наталія Мельник", "ПІ-22"),
            new("Дмитро Шевченко", "ПІ-22"),
            new("Софія Бондаренко", "ПІ-23"),
            new("Андрій Савченко", "ПІ-23"),
            new("Катерина Лисенко", "ПІ-23")  
        };

        static async Task Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            bool isRunning = true;
            while (isRunning)
            {
                Console.WriteLine("\n=== ЗВЕДЕНА ВІДОМІСТЬ УСПІШНОСТІ ===");
                Console.WriteLine("1. Вихід");
                Console.WriteLine("2. Завантажити оцінки (одночасно)");
                Console.WriteLine("3. Завантажити оцінки (послідовно)");
                Console.WriteLine("4. Рейтинг студентів");
                Console.WriteLine("5. Середній бал з кожного предмета в кожній групі");
                Console.WriteLine("6. Боржники (оцінки нижче 60)");
                Console.WriteLine("7. Студенти групи з середнім балом не нижче порогу");
                Console.WriteLine("8. Зберегти рейтинг у JSON-файл");

                int choice = ReadInt("Ваш вибір: ", 1, 8);

                isRunning = choice switch
                {
                    1 => false,
                    2 => await HandleLoadAsync(parallel: true),
                    3 => await HandleLoadAsync(parallel: false),
                    4 => HandleRanking(),
                    5 => HandleGroupSubjectAverages(),
                    6 => HandleDebtors(),
                    7 => HandleGroupThreshold(),
                    8 => await HandleSaveReportAsync(),
                    _ => true
                };
            }

            Console.WriteLine("Роботу програми завершено.");
        }

        static async Task<List<Grade>> LoadHigherMathAsync()
        {
            await Task.Delay(2000); // Імітація затримки сервера 2,0 с
            return new List<Grade>
            {
                new("Олена Коваленко", "Вища математика", 92),
                new("Іван Петренко", "Вища математика", 78),
                new("Марія Бойко", "Вища математика", 55),
                new("Олексій Ткаченко", "Вища математика", 88),
                new("Наталія Мельник", "Вища математика", 71),
                new("Дмитро Шевченко", "Вища математика", 45),
                new("Софія Бондаренко", "Вища математика", 95),
                new("Андрій Савченко", "Вища математика", 63)
                // Катерина Лисенко — немає оцінки
            };
        }

        static async Task<List<Grade>> LoadProgrammingAsync()
        {
            await Task.Delay(1500); // Імітація затримки сервера 1,5 с
            return new List<Grade>
            {
                new("Олена Коваленко", "Програмування", 87),
                new("Іван Петренко", "Програмування", 94),
                new("Марія Бойко", "Програмування", 68),
                new("Олексій Ткаченко", "Програмування", 52),
                new("Наталія Мельник", "Програмування", 81),
                new("Дмитро Шевченко", "Програмування", 76),
                new("Софія Бондаренко", "Програмування", 90),
                new("Андрій Савченко", "Програмування", 58)
                // Катерина Лисенко — немає оцінки
            };
        }

        static async Task<List<Grade>> LoadEnglishAsync()
        {
            await Task.Delay(1000); // Імітація затримки сервера 1,0 с
            return new List<Grade>
            {
                new("Олена Коваленко", "Англійська мова", 75),
                new("Іван Петренко", "Англійська мова", 82),
                new("Марія Бойко", "Англійська мова", 48),
                new("Олексій Ткаченко", "Англійська мова", 91),
                new("Наталія Мельник", "Англійська мова", 66),
                new("Дмитро Шевченко", "Англійська мова", 39),
                new("Софія Бондаренко", "Англійська мова", 88),
                new("Андрій Савченко", "Англійська мова", 72)
            };
        }

        static async Task<bool> HandleLoadAsync(bool parallel)
        {
            Console.WriteLine(parallel
                ? "\nЗавантаження оцінок з 3 кафедр одночасно (Task.WhenAll)..."
                : "\nЗавантаження оцінок з 3 кафедр послідовно (await по черзі)...");

            var sw = Stopwatch.StartNew();
            List<Grade>[] parts;

            if (parallel)
            {
                parts = await Task.WhenAll(
                    LoadHigherMathAsync(),
                    LoadProgrammingAsync(),
                    LoadEnglishAsync());
            }
            else
            {
                parts = new[]
                {
                    await LoadHigherMathAsync(),
                    await LoadProgrammingAsync(),
                    await LoadEnglishAsync()
                };
            }

            sw.Stop();

            // SelectMany об'єднує списки з усіх джерел в єдину колекцію
            _grades = parts.SelectMany(g => g).ToList();

            Console.WriteLine($"Завантажено оцінок: {_grades.Count}. Час виконання: {sw.ElapsedMilliseconds} мс.");
            return true;
        }

        static bool HandleRanking()
        {
            if (!HasData()) return true;

            Console.WriteLine("\n--- Рейтинг студентів (середній бал) ---");

            var ranking = _students
                .GroupJoin(
                    _grades,
                    s => s.Name,
                    g => g.StudentName,
                    (student, gradesGroup) =>
                    {
                        var list = gradesGroup.ToList();
                        return new
                        {
                            student.Name,
                            student.Group,
                            HasGrades = list.Any(),
                            AvgScore = list.Any() ? list.Average(g => g.Score) : (double?)null
                        };
                    })
                .OrderByDescending(x => x.AvgScore.HasValue) // спочатку ті, у кого є оцінки
                .ThenByDescending(x => x.AvgScore)
                .ThenBy(x => x.Name)
                .ToList();

            int place = 1;
            foreach (var item in ranking)
            {
                if (item.HasGrades)
                {
                    Console.WriteLine(
                        $"{place}. {item.Name,-22} | Група: {item.Group,-6} | Середній бал: {item.AvgScore:F2}");
                }
                else
                {
                    Console.WriteLine(
                        $"{place}. {item.Name,-22} | Група: {item.Group,-6} | немає оцінок");
                }
                place++;
            }

            return true;
        }

        static bool HandleGroupSubjectAverages()
        {
            if (!HasData()) return true;

            Console.WriteLine("\n--- Середній бал з кожного предмета в кожній групі ---");

            var averages = _grades
                .Join(
                    _students,
                    g => g.StudentName,
                    s => s.Name,
                    (g, s) => new { s.Group, g.Subject, g.Score })
                .GroupBy(x => new { x.Group, x.Subject })
                .Select(g => new
                {
                    g.Key.Group,
                    g.Key.Subject,
                    AvgScore = g.Average(x => x.Score),
                    Count = g.Count()
                })
                .OrderBy(x => x.Group)
                .ThenBy(x => x.Subject)
                .ToList();

            if (!averages.Any())
            {
                Console.WriteLine("Даних для розрахунку немає.");
                return true;
            }

            foreach (var a in averages)
            {
                Console.WriteLine(
                    $"Група: {a.Group,-6} | Предмет: {a.Subject,-20} | " +
                    $"Середній бал: {a.AvgScore:F2} (оцінок: {a.Count})");
            }

            return true;
        }

        static bool HandleDebtors()
        {
            if (!HasData()) return true;

            Console.WriteLine("\n--- Боржники (хоча б одна оцінка нижче 60) ---");

            var debtors = _students
                .GroupJoin(
                    _grades,
                    s => s.Name,
                    g => g.StudentName,
                    (student, gradesGroup) =>
                    {
                        var lowGrades = gradesGroup.Where(g => g.Score < 60).ToList();
                        return new
                        {
                            student.Name,
                            student.Group,
                            LowSubjects = lowGrades.Select(g => $"{g.Subject} ({g.Score})").ToList()
                        };
                    })
                .Where(x => x.LowSubjects.Any()) // Any — є хоча б одна низька оцінка
                .OrderBy(x => x.Group)
                .ThenBy(x => x.Name)
                .ToList();

            if (!debtors.Any())
            {
                Console.WriteLine("Боржників не знайдено.");
                return true;
            }

            foreach (var d in debtors)
            {
                Console.WriteLine(
                    $"{d.Name,-22} | Група: {d.Group,-6} | Предмети: {string.Join(", ", d.LowSubjects)}");
            }

            return true;
        }

        static bool HandleGroupThreshold()
        {
            if (!HasData()) return true;

            Console.WriteLine("\nДоступні групи: ПІ-21, ПІ-22, ПІ-23");
            string groupName = ReadNonEmpty("Введіть назву групи: ");

            bool groupExists = _students.Any(s => s.Group.Equals(groupName, StringComparison.OrdinalIgnoreCase));
            if (!groupExists)
            {
                Console.WriteLine("Групу не знайдено.");
                return true;
            }

            int threshold = ReadInt("Введіть поріг середнього балу (0–100): ", 0, 100);

            var result =
                (from s in _students
                 where s.Group.Equals(groupName, StringComparison.OrdinalIgnoreCase)
                 join g in _grades on s.Name equals g.StudentName into gradesGroup
                 let list = gradesGroup.ToList()
                 let avg = list.Any() ? list.Average(x => x.Score) : (double?)null
                 where avg.HasValue && avg.Value >= threshold
                 orderby avg descending, s.Name
                 select new
                 {
                     s.Name,
                     AvgScore = avg.Value
                 }).ToList();

            Console.WriteLine($"\n--- Студенти групи {groupName} з середнім балом ≥ {threshold} ---");

            if (!result.Any())
            {
                Console.WriteLine("Студентів, що відповідають критерію, не знайдено.");
                return true;
            }

            foreach (var r in result)
            {
                Console.WriteLine($"{r.Name,-22} | Середній бал: {r.AvgScore:F2}");
            }

            return true;
        }

        static async Task<bool> HandleSaveReportAsync()
        {
            if (!HasData()) return true;

            var report = _students
                .GroupJoin(
                    _grades,
                    s => s.Name,
                    g => g.StudentName,
                    (student, gradesGroup) =>
                    {
                        var list = gradesGroup.ToList();
                        return new
                        {
                            student.Name,
                            student.Group,
                            AverageScore = list.Any() ? Math.Round(list.Average(g => g.Score), 2) : (double?)null,
                            Status = list.Any() ? "є оцінки" : "немає оцінок",
                            GradesCount = list.Count
                        };
                    })
                .OrderByDescending(x => x.AverageScore.HasValue)
                .ThenByDescending(x => x.AverageScore)
                .ThenBy(x => x.Name)
                .ToList();

            string json = JsonSerializer.Serialize(report, _jsonOptions);
            const string fileName = "ranking_report.json";

            try
            {
                await File.WriteAllTextAsync(fileName, json);
                Console.WriteLine($"Рейтинг ({report.Count} записів) успішно збережено у файл {fileName}.");
            }
            catch (IOException ex)
            {
                Console.WriteLine($"Помилка запису файлу звіту: {ex.Message}");
            }

            return true;
        }

        static bool HasData()
        {
            if (_grades.Count > 0)
            {
                return true;
            }

            Console.WriteLine("Дані ще не завантажено. Спочатку оберіть пункт 2 або 3.");
            return false;
        }

        static string ReadNonEmpty(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(input))
                {
                    return input.Trim();
                }
                Console.WriteLine("Помилка: рядок не може бути порожнім.");
            }
        }

        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(Console.ReadLine(), out int value) && value >= min && value <= max)
                {
                    return value;
                }
                Console.WriteLine($"Помилка: введіть ціле число від {min} до {max}.");
            }
        }
    }
}
