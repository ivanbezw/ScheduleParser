using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ExcelDataReader;

namespace JetScheduleParser;

public static class ExcelParser
{
    public static List<Lesson> ReadExcel(string filePath)
    {
        Encoding.RegisterProvider(
            CodePagesEncodingProvider.Instance
        );

        var lessons = new List<Lesson>();

        using var stream = File.Open(
            filePath,
            FileMode.Open,
            FileAccess.Read
        );

        using var reader =
            ExcelReaderFactory.CreateReader(stream);

        var dataSet = reader.AsDataSet();

        if (dataSet.Tables.Count == 0)
        {
            Console.WriteLine("  ✗ В Excel нет листов");
            return lessons;
        }

        Console.WriteLine($"  Листов в Excel: {dataSet.Tables.Count}");

        // Iterate through ALL sheets
        for (int sheetIndex = 0; sheetIndex < dataSet.Tables.Count; sheetIndex++)
        {
            DataTable table = dataSet.Tables[sheetIndex];
            Console.WriteLine($"  Лист {sheetIndex + 1}: '{table.TableName}' ({table.Rows.Count} строк, {table.Columns.Count} колонок)");

            string sheetDate = FindDate(table);
            string currentDate = sheetDate;

            Dictionary<int, string>? currentGroups = null;

            for (int row = 0; row < table.Rows.Count; row++)
            {
                // Поиск даты в строке (для листов с несколькими днями)
                string? rowDate = FindDateInRow(table, row);
                if (!string.IsNullOrEmpty(rowDate))
                {
                    currentDate = rowDate;
                }

                var groups = ReadGroupHeader(table, row);

                if (groups.Count > 0)
                {
                    currentGroups = groups;
                    continue;
                }

                if (currentGroups == null)
                    continue;

                string numberText = GetCell(table, row, 0).Trim();
                string time = GetCell(table, row, 1).Trim();

                // Гибкая проверка номера урока: "1", "1/2", "01", "1 / 2"
                if (!Regex.IsMatch(numberText, @"^\d+(\s*/\s*\d+)?$"))
                {
                    continue;
                }

                string number = numberText;
                Match pairMatch = Regex.Match(numberText, @"^(\d+)\s*/\s*(\d+)$");
                if (pairMatch.Success)
                {
                    int first = int.Parse(pairMatch.Groups[1].Value);
                    number = ((first + 1) / 2).ToString();
                }
                else if (int.TryParse(numberText, out int n))
                {
                    number = n.ToString();
                }

                foreach (var group in currentGroups)
                {
                    int subjectColumn = group.Key;
                    int classroomColumn = group.Key + 1;

                    string lessonText = GetCell(table, row, subjectColumn);
                    string classroom = GetCell(table, row, classroomColumn);

                    if (string.IsNullOrWhiteSpace(lessonText))
                    {
                        continue;
                    }

                    ParseLessonText(
                        lessonText,
                        out string subject,
                        out string teacher
                    );

                    lessons.Add(
                        new Lesson
                        {
                            Date = string.IsNullOrEmpty(currentDate) ? "Unknown" : currentDate,
                            Group = group.Value,
                            Number = number,
                            Time = time,
                            Subject = subject,
                            Teacher = teacher,
                            Classroom = classroom.Trim()
                        }
                    );
                }
            }
        }

        return lessons;
    }

    private static string? FindDateInRow(DataTable table, int row)
    {
        for (int column = 0; column < table.Columns.Count; column++)
        {
            string value = GetCell(table, row, column);
            if (string.IsNullOrWhiteSpace(value)) continue;

            Match match = Regex.Match(value, @"\d{2}\.\d{2}\.\d{4}");
            if (match.Success) return match.Value;
        }
        return null;
    }

    private static Dictionary<int, string> ReadGroupHeader(
        DataTable table,
        int row)
    {
        var groups =
            new Dictionary<int, string>();

        for (
            int column = 2;
            column < table.Columns.Count;
            column += 2)
        {
            string value = GetCell(
                table,
                row,
                column
            ).Trim();

            if (string.IsNullOrWhiteSpace(value))
                continue;

            if (Regex.IsMatch(
                    value,
                    @"^\d{3}[А-Яа-яA-Za-z]?$"))
            {
                groups[column] = value;
            }
        }

        return groups;
    }

    private static void ParseLessonText(
        string text,
        out string subject,
        out string teacher)
    {
        string[] lines = text
            .Split(
                new[] { '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries
            )
            .Select(x => x.Trim())
            .Where(x =>
                !string.IsNullOrWhiteSpace(x))
            .ToArray();

        if (lines.Length == 0)
        {
            subject = "";
            teacher = "";

            return;
        }

        subject = lines[0];

        teacher =
            lines.Length >= 2
                ? lines[1]
                : "";
    }

    private static string FindDate(
        DataTable table)
    {
        for (
            int row = 0;
            row < table.Rows.Count;
            row++)
        {
            for (
                int column = 0;
                column < table.Columns.Count;
                column++)
            {
                string value = GetCell(
                    table,
                    row,
                    column
                );

                if (string.IsNullOrWhiteSpace(
                        value))
                {
                    continue;
                }

                Match match = Regex.Match(
                    value,
                    @"\d{2}\.\d{2}\.\d{4}"
                );

                if (match.Success)
                    return match.Value;
            }
        }

        return "";
    }

    private static string GetCell(
        DataTable table,
        int row,
        int column)
    {
        if (
            row < 0 ||
            row >= table.Rows.Count ||
            column < 0 ||
            column >= table.Columns.Count
        )
        {
            return "";
        }

        return table.Rows[row][column]
            ?.ToString()
            ?? "";
    }

    private static string NormalizeTime(string t) =>
        t
            .Replace('.', ':')
            .Trim()
            .PadLeft(5, '0');

    private static (string start, string end) ParseTimeRange(string time)
    {
        var match = Regex.Match(
            time,
            @"(?<start>\d{1,2}[:\.]\d{2})\s*[-–—]\s*(?<end>\d{1,2}[:\.]\d{2})"
        );

        if (match.Success)
        {
            var start = NormalizeTime(match.Groups["start"].Value);
            var end = NormalizeTime(match.Groups["end"].Value);
            return (start, end);
        }

        // If no range found, return the same time for both start and end
        var t = NormalizeTime(time);
        return (t, t);
    }
}