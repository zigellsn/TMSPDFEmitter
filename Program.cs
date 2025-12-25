/* * Copyright 2019-2026 Simon Zigelli
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

using System.Text;
using QuestPDF;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using TMSPDFEmitter;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => { options.Limits.MaxRequestBodySize = 524_288_000; });

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddRequestDecompression();

Settings.License = LicenseType.Community;

var app = builder.Build();

app.MapOpenApi("/openapi/api.yaml");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseRequestDecompression();

app.MapPost("/api/build", (Container dataContainer, ILogger<Program> logger) =>
    {
        logger.LogInformation("Starte PDF-Generierung für: {PageName}", dataContainer.Page.Name);
        var document = CreateDocument(dataContainer);
        var pdf = document.GeneratePdf();
        pdf = AddAttachments(pdf, dataContainer);
        return Results.File(pdf, "application/pdf", $"map_{DateTime.Now:yyyyddMM_HHmmss}.pdf");
    })
    .WithName("GetMap");

app.Run();
return;

byte[] AddAttachments(byte[] bytes, Container container)
{
    Dictionary<string, byte[]> worldFiles = container.Buffers
        .Where(buffer => buffer is { WorldFile: not null, Name: not null, MediaType: not ContentMediaType.SvgXml })
        .ToDictionary(buffer => buffer.Name!, buffer => buffer.WorldFile!);

    Dictionary<string, byte[]> kmlFiles = container.Buffers
        .Where(buffer => buffer is { KmlFile: not null, Name: not null })
        .ToDictionary(buffer => buffer.Name!, buffer => buffer.KmlFile!);

    if (worldFiles.Count == 0 && kmlFiles.Count == 0) return bytes;

    var tempFilePath = Path.GetTempFileName();
    File.WriteAllBytes(tempFilePath, bytes);
    var doc = DocumentOperation.LoadFile(tempFilePath);
    foreach (var worldFile in worldFiles)
    {
        var filePath = Path.Combine(Path.GetTempPath(), $"{worldFile.Key}_w.txt");
        File.WriteAllBytes(filePath, worldFile.Value);
        doc.AddAttachment(new DocumentOperation.DocumentAttachment
        {
            FilePath = filePath,
            Description = $"World file for {worldFile.Key}",
            MimeType = "text/plain",
            Relationship = DocumentOperation.DocumentAttachmentRelationship.Data,
            CreationDate = DateTime.UtcNow,
            ModificationDate = DateTime.UtcNow,
            Replace = true
        });
    }

    foreach (var kmlFile in kmlFiles)
    {
        var filePath = Path.Combine(Path.GetTempPath(), $"{kmlFile.Key}.kml");
        File.WriteAllBytes(filePath, kmlFile.Value);
        doc.AddAttachment(new DocumentOperation.DocumentAttachment
        {
            FilePath = filePath,
            Description = $"KML file for {kmlFile.Key}",
            MimeType = "application/vnd.google-earth.kml+xml",
            Relationship = DocumentOperation.DocumentAttachmentRelationship.Data,
            CreationDate = DateTime.UtcNow,
            ModificationDate = DateTime.UtcNow,
            Replace = true
        });
    }

    tempFilePath = Path.GetTempFileName();
    doc.Save(tempFilePath);

    foreach (var worldFile in worldFiles)
    {
        var filePath = Path.Combine(Path.GetTempPath(), $"{worldFile.Key}_w.txt");
        File.Delete(filePath);
    }

    foreach (var kmlFile in kmlFiles)
    {
        var filePath = Path.Combine(Path.GetTempPath(), $"{kmlFile.Key}.kml");
        File.Delete(filePath);
    }

    var result = File.ReadAllBytes(tempFilePath);
    File.Delete(tempFilePath);
    return result;
}

IDocument CreateDocument(Container dataContainer)
{
    return Document.Create(container =>
    {
        container.Page(page =>
        {
            var pageSize = (dataContainer.Page.PageSize == Page.CustomPageSize &&
                            dataContainer.Page.PhysicalSize != null
                ? new PageSize(dataContainer.Page.PhysicalSize[0], dataContainer.Page.PhysicalSize[1])
                : dataContainer.Page.PageSize) ?? PageSizes.A4;

            page.Size(dataContainer.Page.Orientation == Orientation.Landscape
                ? pageSize.Landscape()
                : pageSize.Portrait());

            if (dataContainer.Page.Margins == null)
            {
                page.Margin(36, Unit.Millimetre);
            }

            switch (dataContainer.Page.Margins?.Length)
            {
                case 1:
                    page.Margin(dataContainer.Page.Margins[0], Unit.Millimetre);
                    break;
                case 2:
                    page.MarginHorizontal(dataContainer.Page.Margins[0], Unit.Millimetre);
                    page.MarginVertical(dataContainer.Page.Margins[1], Unit.Millimetre);
                    break;
                case 4:
                    page.MarginRight(dataContainer.Page.Margins[0], Unit.Millimetre);
                    page.MarginTop(dataContainer.Page.Margins[1], Unit.Millimetre);
                    page.MarginLeft(dataContainer.Page.Margins[2], Unit.Millimetre);
                    page.MarginBottom(dataContainer.Page.Margins[3], Unit.Millimetre);
                    break;
            }

            page.PageColor(Colors.White);
            page.DefaultTextStyle(x => x.FontSize(12));

            page.Content()
                .Container()
                .Column(column =>
                {
                    column.Spacing(30);
                    var keywords = "";
                    foreach (var imgBuffer in dataContainer.Buffers)
                    {
                        if (imgBuffer.Buffer == null) continue;
                        var ppi = 72.0f;
                        var name = "";

                        if (imgBuffer.Ppi != null)
                        {
                            ppi = imgBuffer.Ppi.Value;
                        }

                        keywords = $"{keywords}{imgBuffer.Name}, ";

                        if (dataContainer.Page.PageDecoration == true)
                        {
                            name = imgBuffer.Name ?? "";
                        }

                        var size0 = imgBuffer.Size is { Length: > 0 } ? imgBuffer.Size[0] : 0;
                        var size1 = imgBuffer.Size is { Length: > 1 } ? imgBuffer.Size[1] : 0;

                        var width = (size0 / ppi * 72.0f);
                        var height = (size1 / ppi * 72.0f);

                        var qW = pageSize.Width / width;
                        var qH = pageSize.Height / height;

                        if (qW < 1 || qH < 1)
                        {
                            var q = qW;
                            if (qH < qW)
                            {
                                q = qH;
                            }

                            width *= q;
                            height *= q;
                        }

                        column.Item().PreventPageBreak().Column(map =>
                        {
                            map.Spacing(10);
                            map.Item().Text(name);
                            switch (imgBuffer.MediaType)
                            {
                                case ContentMediaType.Png:
                                case ContentMediaType.Webp:

                                    map.Item()
                                        .MaxWidth(width)
                                        .MaxHeight(height)
                                        .Image(imgBuffer.Buffer)
                                        .UseOriginalImage()
                                        .FitArea()
                                        .WithRasterDpi((int)ppi);
                                    break;
                                case ContentMediaType.SvgXml:
                                    var svg = Encoding.UTF8.GetString(imgBuffer.Buffer, 0, imgBuffer.Buffer.Length);
                                    map.Item()
                                        .MaxWidth(width)
                                        .MaxHeight(height)
                                        .ScaleToFit()
                                        .Svg(svg);
                                    break;
                                case ContentMediaType.Pdf:
                                // using var pdfStream = new MemoryStream(imgBuffer.Buffer ?? Array.Empty<byte>());
                                // image = CreatePdfImage(pdfStream, width, height);
                                default:
                                    break;
                            }
                        });
                    }
                });

            page.Footer()
                .AlignCenter()
                .Text(x =>
                {
                    x.Span("Page ");
                    x.CurrentPageNumber();
                    x.Span(
                        $" | Created at {DateTime.Now:yyyy-MM-dd HH:mm:ss} by Territorium Map Renderer v{dataContainer.Version}");
                });
        });
    }).WithMetadata(new DocumentMetadata
    {
        Title = $"Territories of {dataContainer.Page.Name}",
        Creator = "Territorium Map Renderer",
        Keywords = "maps, data, world file, territories, territorium",
        CreationDate = DateTime.Now,
        Subject = $"Territories of {dataContainer.Page.Name}"
    });
}