using System.Globalization;
using ClosedXML.Excel;
using EnviosExpress.API.Dtos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace EnviosExpress.API.Services
{
    /// <summary>
    /// Convierte cualquier ReporteDto en un archivo Excel (.xlsx) o PDF.
    /// Como todos los reportes tienen la misma forma (columnas + filas),
    /// una sola clase sirve para exportar los seis reportes.
    /// </summary>
    public class ExportadorReportes
    {
        private static readonly CultureInfo Cultura = new CultureInfo("es-PA");

        // ===================== EXCEL (ClosedXML) =====================
        public byte[] AExcel(ReporteDto reporte)
        {
            using XLWorkbook libro = new XLWorkbook();
            IXLWorksheet hoja = libro.Worksheets.Add("Reporte");

            hoja.Cell(1, 1).Value = "Envíos Express - " + reporte.Titulo;
            hoja.Cell(1, 1).Style.Font.Bold = true;
            hoja.Cell(1, 1).Style.Font.FontSize = 14;
            hoja.Cell(2, 1).Value = reporte.Descripcion ?? "";
            hoja.Cell(3, 1).Value = "Generado: " + reporte.FechaGeneracion.ToString("dd/MM/yyyy HH:mm");

            int filaEncabezado = 5;
            int totalColumnas = reporte.Columnas.Count;

            for (int c = 0; c < totalColumnas; c++)
            {
                hoja.Cell(filaEncabezado, c + 1).Value = reporte.Columnas[c];
            }

            IXLRange encabezado = hoja.Range(filaEncabezado, 1, filaEncabezado, totalColumnas);
            encabezado.Style.Font.Bold = true;
            encabezado.Style.Font.FontColor = XLColor.White;
            encabezado.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E79");

            int fila = filaEncabezado + 1;
            foreach (List<object> datos in reporte.Filas)
            {
                for (int c = 0; c < totalColumnas; c++)
                {
                    object valor = c < datos.Count ? datos[c] : null;
                    string tipo = c < reporte.Tipos.Count ? reporte.Tipos[c] : "texto";
                    AsignarCelda(hoja.Cell(fila, c + 1), valor, tipo);
                }
                fila++;
            }

            fila++;
            foreach (string total in reporte.Totales)
            {
                hoja.Cell(fila, 1).Value = total;
                hoja.Cell(fila, 1).Style.Font.Bold = true;
                fila++;
            }

            hoja.Columns().AdjustToContents();

            using MemoryStream memoria = new MemoryStream();
            libro.SaveAs(memoria);
            return memoria.ToArray();
        }

        private static void AsignarCelda(IXLCell celda, object valor, string tipo)
        {
            if (valor == null)
            {
                return;
            }

            switch (valor)
            {
                case DateTime fecha:
                    celda.Value = fecha;
                    celda.Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
                    break;
                case decimal numero:
                    celda.Value = (double)numero;
                    celda.Style.NumberFormat.Format = tipo == "moneda" ? "$#,##0.00"
                                                    : tipo == "porcentaje" ? "0.00\"%\""
                                                    : "#,##0.00";
                    break;
                case int entero:
                    celda.Value = entero;
                    break;
                case bool logico:
                    celda.Value = logico ? "Sí" : "No";
                    break;
                default:
                    celda.Value = valor.ToString();
                    break;
            }
        }

        // ===================== PDF (QuestPDF) =====================
        public byte[] APdf(ReporteDto reporte)
        {
            Document documento = Document.Create(contenedor =>
            {
                contenedor.Page(pagina =>
                {
                    pagina.Size(PageSizes.Letter.Landscape());
                    pagina.Margin(25);
                    pagina.DefaultTextStyle(estilo => estilo.FontSize(9));

                    pagina.Header().Column(columna =>
                    {
                        columna.Item().Text("Envíos Express").FontSize(16).Bold().FontColor(Colors.Blue.Darken3);
                        columna.Item().Text(reporte.Titulo).FontSize(13).SemiBold();
                        columna.Item().Text(reporte.Descripcion ?? "").FontColor(Colors.Grey.Darken1);
                        columna.Item().PaddingBottom(8)
                            .Text("Generado: " + reporte.FechaGeneracion.ToString("dd/MM/yyyy HH:mm"))
                            .FontColor(Colors.Grey.Darken1);
                    });

                    pagina.Content().Column(columna =>
                    {
                        columna.Item().Table(tabla =>
                        {
                            tabla.ColumnsDefinition(definicion =>
                            {
                                foreach (string _ in reporte.Columnas)
                                {
                                    definicion.RelativeColumn();
                                }
                            });

                            tabla.Header(encabezado =>
                            {
                                foreach (string nombre in reporte.Columnas)
                                {
                                    encabezado.Cell().Background(Colors.Blue.Darken3).Padding(4)
                                        .Text(nombre).FontColor(Colors.White).Bold();
                                }
                            });

                            if (reporte.Filas.Count == 0)
                            {
                                tabla.Cell().ColumnSpan((uint)reporte.Columnas.Count).Padding(6)
                                    .Text("No hay datos para los filtros seleccionados.").Italic();
                            }

                            foreach (List<object> datos in reporte.Filas)
                            {
                                for (int c = 0; c < reporte.Columnas.Count; c++)
                                {
                                    object valor = c < datos.Count ? datos[c] : null;
                                    string tipo = c < reporte.Tipos.Count ? reporte.Tipos[c] : "texto";

                                    var celda = tabla.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(3);
                                    if (EsNumerico(tipo))
                                    {
                                        celda.AlignRight().Text(Formatear(valor, tipo));
                                    }
                                    else
                                    {
                                        celda.Text(Formatear(valor, tipo));
                                    }
                                }
                            }
                        });

                        foreach (string total in reporte.Totales)
                        {
                            columna.Item().PaddingTop(6).Text(total).Bold();
                        }
                    });

                    pagina.Footer().AlignCenter().Text(texto =>
                    {
                        texto.Span("Página ");
                        texto.CurrentPageNumber();
                        texto.Span(" de ");
                        texto.TotalPages();
                    });
                });
            });

            return documento.GeneratePdf();
        }

        private static bool EsNumerico(string tipo)
        {
            return tipo == "entero" || tipo == "decimal" || tipo == "moneda" || tipo == "porcentaje";
        }

        /// <summary>Convierte un valor a texto según su tipo (moneda, fecha, porcentaje...).</summary>
        public static string Formatear(object valor, string tipo)
        {
            if (valor == null)
            {
                return "";
            }

            switch (tipo)
            {
                case "moneda":
                    return "$" + Convert.ToDecimal(valor).ToString("N2", Cultura);
                case "decimal":
                    return Convert.ToDecimal(valor).ToString("N2", Cultura);
                case "porcentaje":
                    return Convert.ToDecimal(valor).ToString("N2", Cultura) + " %";
                case "entero":
                    return Convert.ToInt32(valor).ToString(Cultura);
                case "fecha":
                    return valor is DateTime fecha ? fecha.ToString("dd/MM/yyyy HH:mm") : valor.ToString();
                default:
                    return valor.ToString();
            }
        }
    }
}
