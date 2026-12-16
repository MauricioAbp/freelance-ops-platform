using System.Globalization;
using FreelanceOps.Api.DTOs;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FreelanceOps.Api.Services;

public class CotizacionPdfService
{
    public byte[] Generar(CotizacionPdfDto cotizacion)
    {
        var subtotal = cotizacion.Items.Sum(item => item.Cantidad * item.PrecioUnitario);
        var total = subtotal - cotizacion.Descuento;

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(style => style.FontFamily("Arial").FontSize(10));

                page.Header().Column(header =>
                {
                    header.Item()
                        .Text("FREELANCEOPS")
                        .FontSize(20)
                        .Bold()
                        .FontColor(Colors.Blue.Darken2);

                    header.Item()
                        .Text("Propuesta de servicios profesionales")
                        .FontSize(10)
                        .FontColor(Colors.Grey.Darken1);
                });

                page.Content().PaddingVertical(20).Column(content =>
                {
                    content.Spacing(18);

                    content.Item().Row(row =>
                    {
                        row.RelativeItem().Column(client =>
                        {
                            client.Item().Text("CLIENTE").FontSize(9).Bold().FontColor(Colors.Grey.Darken1);
                            client.Item().Text(cotizacion.ClienteNombre).FontSize(13).Bold();

                            if (!string.IsNullOrWhiteSpace(cotizacion.ClienteEmpresa))
                                client.Item().Text(cotizacion.ClienteEmpresa);

                            if (!string.IsNullOrWhiteSpace(cotizacion.ClienteEmail))
                                client.Item().Text(cotizacion.ClienteEmail);

                            if (!string.IsNullOrWhiteSpace(cotizacion.ClienteTelefono))
                                client.Item().Text(cotizacion.ClienteTelefono);
                        });

                        row.ConstantItem(180).AlignRight().Column(details =>
                        {
                            details.Item().Text($"COTIZACIÓN {cotizacion.Codigo}")
                                .FontSize(12)
                                .Bold()
                                .FontColor(Colors.Blue.Darken2);

                            details.Item().Text($"Emisión: {cotizacion.Fecha:dd/MM/yyyy}");
                            details.Item().Text($"Válida hasta: {cotizacion.FechaValidez:dd/MM/yyyy}");
                            details.Item().Text($"Estado: {cotizacion.Estado}");
                        });
                    });

                    content.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(5);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(HeaderCell).Text("Descripción").FontColor(Colors.White).Bold();
                            header.Cell().Element(HeaderCell).AlignRight().Text("Cant.").FontColor(Colors.White).Bold();
                            header.Cell().Element(HeaderCell).AlignRight().Text("P. unitario").FontColor(Colors.White).Bold();
                            header.Cell().Element(HeaderCell).AlignRight().Text("Importe").FontColor(Colors.White).Bold();
                        });

                        foreach (var item in cotizacion.Items)
                        {
                            var importe = item.Cantidad * item.PrecioUnitario;

                            table.Cell().Element(BodyCell).Text(item.Descripcion);
                            table.Cell().Element(BodyCell).AlignRight().Text(item.Cantidad.ToString());
                            table.Cell().Element(BodyCell).AlignRight().Text(FormatearMoneda(item.PrecioUnitario));
                            table.Cell().Element(BodyCell).AlignRight().Text(FormatearMoneda(importe));
                        }
                    });

                    content.Item().AlignRight().Width(230).Column(totals =>
                    {
                        totals.Item().Row(row =>
                        {
                            row.RelativeItem().Text("Subtotal");
                            row.ConstantItem(100).AlignRight().Text(FormatearMoneda(subtotal));
                        });

                        totals.Item().Row(row =>
                        {
                            row.RelativeItem().Text("Descuento");
                            row.ConstantItem(100).AlignRight().Text(FormatearMoneda(cotizacion.Descuento));
                        });

                        totals.Item().PaddingTop(5).BorderTop(1).BorderColor(Colors.Grey.Lighten1).Row(row =>
                        {
                            row.RelativeItem().Text("TOTAL").Bold().FontSize(12);
                            row.ConstantItem(100).AlignRight().Text(FormatearMoneda(total))
                                .Bold()
                                .FontSize(12)
                                .FontColor(Colors.Blue.Darken2);
                        });
                    });

                    if (!string.IsNullOrWhiteSpace(cotizacion.Observaciones))
                    {
                        content.Item().PaddingTop(10).Column(notes =>
                        {
                            notes.Item().Text("OBSERVACIONES").Bold().FontColor(Colors.Grey.Darken1);
                            notes.Item().Text(cotizacion.Observaciones);
                        });
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("FreelanceOps  |  Página ");
                    text.CurrentPageNumber();
                    text.Span(" de ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static string FormatearMoneda(decimal amount) =>
        $"S/ {amount.ToString("N2", CultureInfo.GetCultureInfo("es-PE"))}";

    private static IContainer HeaderCell(IContainer container) =>
        container
            .Background(Colors.Blue.Darken2)
            .PaddingVertical(8)
            .PaddingHorizontal(6);

    private static IContainer BodyCell(IContainer container) =>
        container
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(8)
            .PaddingHorizontal(6);
}
