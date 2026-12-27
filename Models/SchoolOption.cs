using Microsoft.AspNetCore.Mvc.Rendering;

namespace EduTaskVLE.Models
{
    public static class SchoolOptions
    {
        public static readonly int[] Forms = { 1, 2, 3, 4, 5, 6 };

        public static readonly string[] CommonSubjects =
        {
            "Bahasa Melayu", "Bahasa Inggeris", "Matematik", "Matematik Tambahan",
            "Sains", "Sejarah", "Geografi", "Pendidikan Islam",
            "Pendidikan Jasmani dan Kesihatan", "Pendidikan Seni Visual",
            "Reka Bentuk dan Teknologi", "Teknologi Maklumat dan Komunikasi",
            "Fizik", "Kimia", "Biologi", "Prinsip Akaun", "Ekonomi", "Perniagaan",
            "Kesusasteraan Melayu", "Bahasa Arab"
        };

        public static readonly string[] ClassStreams =
        {
            "Oxford", "Cambridge", "Harvard"
        };

        public static SelectList FormItems(int? selected = null)
        {
            var items = Forms.Select(f => new { Value = f, Text = "Form " + f });
            return new SelectList(items, "Value", "Text", selected);
        }

        public static SelectList StreamItems(string? selected = null)
        {
            var items = ClassStreams.Select(s => new { Value = s, Text = s }).ToList();
            items.Add(new { Value = "__other", Text = "Other (type a new name)" });
            return new SelectList(items, "Value", "Text", selected);
        }
    }
}