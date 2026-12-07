using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Packaging;
using System.Linq;
using System.Security;
using System.Text;

namespace ВМФ_Мазина
{
    // Запись настоящего файла Excel (.xlsx) без сторонних библиотек.
    // .xlsx — это zip-архив с несколькими XML-файлами (формат Office Open XML);
    // архив собирает System.IO.Packaging из WindowsBase, который уже есть в любом WPF-проекте.
    public static class ExcelExport
    {
        // Все роли — Выгрузка: таблица (заголовки + строки) в файл .xlsx; числа пишутся числами, текст — текстом
        public static void Save(string path, string sheetName, IList<string> headers, IEnumerable<object[]> rows,
                                IList<double> columnWidths)
        {
            if (File.Exists(path))
                File.Delete(path);

            using (var package = Package.Open(path, FileMode.Create))
            {
                var workbookUri = new Uri("/xl/workbook.xml", UriKind.Relative);
                var sheetUri = new Uri("/xl/worksheets/sheet1.xml", UriKind.Relative);
                var stylesUri = new Uri("/xl/styles.xml", UriKind.Relative);
                const string mainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
                const string relNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

                // книга: один лист
                var workbook = package.CreatePart(workbookUri,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml");
                Write(workbook, $"<workbook xmlns=\"{mainNs}\" xmlns:r=\"{relNs}\"><sheets>" +
                    $"<sheet name=\"{Xml(sheetName)}\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
                package.CreateRelationship(workbookUri, TargetMode.Internal, relNs + "/officeDocument", "rId1");

                // стили: 0 — обычный, 1 — жирный (заголовки)
                var styles = package.CreatePart(stylesUri,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml");
                Write(styles, $"<styleSheet xmlns=\"{mainNs}\">" +
                    "<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
                    "<font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>" +
                    "<fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills>" +
                    "<borders count=\"1\"><border/></borders>" +
                    "<cellStyleXfs count=\"1\"><xf/></cellStyleXfs>" +
                    "<cellXfs count=\"2\"><xf fontId=\"0\"/><xf fontId=\"1\" applyFont=\"1\"/></cellXfs>" +
                    "</styleSheet>");
                workbook.CreateRelationship(stylesUri, TargetMode.Internal, relNs + "/styles", "rId2");

                // лист: ширина столбцов, строка заголовков, данные
                var sb = new StringBuilder($"<worksheet xmlns=\"{mainNs}\"><cols>");
                for (int c = 0; c < columnWidths.Count; c++)
                    sb.Append($"<col min=\"{c + 1}\" max=\"{c + 1}\" width=\"{columnWidths[c].ToString(CultureInfo.InvariantCulture)}\" customWidth=\"1\"/>");
                sb.Append("</cols><sheetData>");
                sb.Append(Row(1, headers.Cast<object>().ToArray(), bold: true));
                int r = 2;
                foreach (var row in rows)
                    sb.Append(Row(r++, row, bold: false));
                sb.Append("</sheetData></worksheet>");

                var sheet = package.CreatePart(sheetUri,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");
                Write(sheet, sb.ToString());
                workbook.CreateRelationship(sheetUri, TargetMode.Internal, relNs + "/worksheet", "rId1");
            }
        }

        // Одна строка листа: число — числовая ячейка, остальное — текст
        private static string Row(int index, object[] values, bool bold)
        {
            var sb = new StringBuilder($"<row r=\"{index}\">");
            string style = bold ? " s=\"1\"" : "";
            foreach (var v in values)
            {
                if (v is int || v is double || v is decimal)
                    sb.Append($"<c{style}><v>{Convert.ToString(v, CultureInfo.InvariantCulture)}</v></c>");
                else
                    sb.Append($"<c t=\"inlineStr\"{style}><is><t>{Xml(Convert.ToString(v))}</t></is></c>");
            }
            return sb.Append("</row>").ToString();
        }

        private static string Xml(string text) => SecurityElement.Escape(text ?? "");

        private static void Write(PackagePart part, string xml)
        {
            using (var writer = new StreamWriter(part.GetStream(FileMode.Create, FileAccess.Write), new UTF8Encoding(false)))
                writer.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" + xml);
        }
    }
}
