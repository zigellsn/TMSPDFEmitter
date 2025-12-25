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

using System.Text.Json;
using System.Text.Json.Serialization;
using QuestPDF.Helpers;

namespace TMSPDFEmitter;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ContainerMediaType
{
    [JsonStringEnumMemberName("application/pdf")]
    Pdf,

    [JsonStringEnumMemberName("image/svg+xml")]
    Svg,
    
    [JsonStringEnumMemberName("application/epub+zip")]
    Epub,
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ContentMediaType
{
    [JsonStringEnumMemberName("image/png")]
    Png,

    [JsonStringEnumMemberName("image/svg+xml")]
    SvgXml,

    [JsonStringEnumMemberName("image/webp")]
    Webp,

    [JsonStringEnumMemberName("application/pdf")]
    Pdf
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Orientation
{
    [JsonStringEnumMemberName("landscape")]
    Landscape,

    [JsonStringEnumMemberName("portrait")] Portrait,
}

public class PageSizeConverter : JsonConverter<PageSize>
{
    public override PageSize Read(ref Utf8JsonReader reader, Type typeToConvert,
        JsonSerializerOptions options)
    {
        var enumString = reader.GetString()?.ToUpperInvariant();
        return enumString switch
        {
            "A0" => PageSizes.A0,
            "A1" => PageSizes.A1,
            "A2" => PageSizes.A2,
            "A3" => PageSizes.A3,
            "A4" => PageSizes.A4,
            "A5" => PageSizes.A5,
            "A6" => PageSizes.A6,
            "A7" => PageSizes.A7,
            "A8" => PageSizes.A8,
            "A9" => PageSizes.A9,
            "A10" => PageSizes.A10,
            "B0" => PageSizes.B0,
            "B1" => PageSizes.B1,
            "B2" => PageSizes.B2,
            "B3" => PageSizes.B3,
            "B4" => PageSizes.B4,
            "B5" => PageSizes.B5,
            "B6" => PageSizes.B6,
            "B7" => PageSizes.B7,
            "B8" => PageSizes.B8,
            "B9" => PageSizes.B9,
            "B10" => PageSizes.B10,
            "LETTER" => PageSizes.Letter,
            "LEGAL" => PageSizes.Legal,
            "TABLOID" => PageSizes.Tabloid,
            "LEDGER" => PageSizes.Ledger,
            "JUNIOR_LEGAL" => new PageSize(127, 203),
            "HALF_LETTER" => new PageSize(140, 216),
            "GOV_LETTER" => new PageSize(203, 267),
            "GOV_LEGAL" => new PageSize(216, 330),
            "ANSI_A" => new PageSize(216, 279),
            "ANSI_B" => new PageSize(279, 432),
            "ANSI_C" => new PageSize(432, 559),
            "ANSI_D" => new PageSize(559, 864),
            "ANSI_E" => new PageSize(864, 1118),
            "ARCH_A" => PageSizes.ARCH_A,
            "ARCH_B" => PageSizes.ARCH_B,
            "ARCH_C" => PageSizes.ARCH_C,
            "ARCH_D" => PageSizes.ARCH_D,
            "ARCH_E" => PageSizes.ARCH_E,
            "ARCH_E1" => PageSizes.ARCH_E1,
            "ARCH_E2" => PageSizes.ARCH_E2,
            "ARCH_E3" => PageSizes.ARCH_E3,
            "POSTCARD" => PageSizes.Postcard,
            "EXECUTIVE" => PageSizes.Executive,
            "CUSTOM" => Page.CustomPageSize,
            _ => PageSizes.A4,
        };
    }

    public override void Write(Utf8JsonWriter writer, PageSize value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

public record ResultBuffer(
    string? Name,
    byte[]? Buffer,
    byte[]? WorldFile,
    byte[]? KmlFile,
    string Message,
    float[]? Size,
    ContentMediaType MediaType,
    float? Ppi);

public record Page(
    ContainerMediaType MediaType,
    string? Name,
    [property: JsonConverter(typeof(PageSizeConverter))]
    PageSize? PageSize,
    float[]? PhysicalSize, // Only with pageSize = CUSTOM
    float? Ppi,
    float[]? Margins, // Right, Top, Left, Bottom
    Orientation? Orientation,
    bool? PageDecoration = true)
{
    public static readonly PageSize CustomPageSize = new(0, 0);
}

public record Container(Page Page, List<ResultBuffer> Buffers, string Version);