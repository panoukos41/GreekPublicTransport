#nullable disable

using System.Text.Json;
using System.Text.Json.Serialization;

namespace GPT.Features.Bus.Oasa;

/// <summary>
/// A line from the webGetLinesWithMLInfo endpoint, with the master line info.
/// </summary>
internal sealed class LineMlDto
{
    [JsonPropertyName("line_code")]
    public string LineCode { get; init; }

    [JsonPropertyName("line_id")]
    public string LineId { get; init; }

    [JsonPropertyName("line_descr")]
    public string DescriptionGr { get; init; }

    [JsonPropertyName("line_descr_eng")]
    public string DescriptionEn { get; init; }

    [JsonPropertyName("ml_code")]
    public string MasterLineCode { get; init; }

    [JsonPropertyName("sdc_code")]
    public string SdcCode { get; init; }

    [JsonPropertyName("mld_master")]
    public string MasterFlag { get; init; }
}

/// <summary>
/// A master line from the webGetMasterLines endpoint.
/// </summary>
internal sealed class MasterLineDto
{
    [JsonPropertyName("ml_code")]
    public string MasterLineCode { get; init; }

    [JsonPropertyName("ml_id")]
    public string MasterLineId { get; init; }

    [JsonPropertyName("ml_descr")]
    public string DescriptionGr { get; init; }

    [JsonPropertyName("ml_descr_eng")]
    public string DescriptionEn { get; init; }

    [JsonPropertyName("sdc_code")]
    public string SdcCode { get; init; }

    [JsonPropertyName("line_code")]
    public string LineCode { get; init; }

    [JsonPropertyName("is_complex")]
    public string IsComplex { get; init; }
}

internal sealed class RouteDto
{
    [JsonPropertyName("RouteCode")]
    public string RouteCode { get; set; }

    [JsonPropertyName("LineCode")]
    public string LineCode { get; set; }

    [JsonPropertyName("RouteDescr")]
    public string DescriptionGr { get; set; }

    [JsonPropertyName("RouteDescrEng")]
    public string DescriptionEn { get; set; }

    /// <summary>1 outbound, 2 inbound.</summary>
    [JsonPropertyName("RouteType")]
    public string RouteType { get; set; }

    [JsonPropertyName("RouteDistance")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public double Distance { get; set; }

    public sealed class Stop
    {
        [JsonPropertyName("StopCode")]
        public string StopCode { get; init; }

        [JsonPropertyName("StopDescr")]
        public string DescriptionGr { get; init; }

        [JsonPropertyName("StopDescrEng")]
        public string DescriptionEn { get; init; }

        [JsonPropertyName("StopID")]
        public string PublicId { get; init; }

        [JsonPropertyName("StopStreet")]
        public string Street { get; init; }

        [JsonPropertyName("StopHeading")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int? Heading { get; init; }

        [JsonPropertyName("StopLat")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public double Latitude { get; init; }

        [JsonPropertyName("StopLng")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public double Longitude { get; init; }

        [JsonPropertyName("StopAmea")]
        public string IsAmea { get; init; }
    }
}

internal sealed class StopDto
{
    [JsonPropertyName("stop_id")]
    public string StopCode { get; init; }

    [JsonPropertyName("stop_descr")]
    public string DescriptionGr { get; init; }

    [JsonPropertyName("stop_descr_matrix_eng")]
    public string DescriptionEn { get; init; }

    [JsonPropertyName("stop_heading")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int? Heading { get; init; }

    [JsonPropertyName("stop_lat")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public double Latitude { get; init; }

    [JsonPropertyName("stop_lng")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public double Longitude { get; init; }

    public sealed class Route
    {
        [JsonPropertyName("RouteCode")]
        public string RouteCode { get; init; }

        [JsonPropertyName("LineCode")]
        public string LineCode { get; init; }

        [JsonPropertyName("LineID")]
        public string LineId { get; init; }

        [JsonPropertyName("hidden")]
        public string Hidden { get; init; }

        [JsonPropertyName("RouteDescr")]
        public string DescriptionGr { get; init; }

        [JsonPropertyName("RouteDescrEng")]
        public string DescriptionEn { get; init; }

        [JsonPropertyName("RouteType")]
        public string RouteType { get; init; }

        [JsonPropertyName("RouteDistance")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public double Distance { get; init; }
    }
}

internal sealed class ScheduleDto
{
    [JsonPropertyName("sdc_descr")]
    public string SdcDescrGr { get; init; }

    [JsonPropertyName("sdc_descr_eng")]
    public string SdcDescrEng { get; init; }

    [JsonPropertyName("sdc_code")]
    public string SdcCode { get; init; }
}

internal sealed class ScheduleTimetableDto
{
    [JsonPropertyName("go")]
    public ScheduleEntryDto[] Go { get; init; }

    [JsonPropertyName("come")]
    public ScheduleEntryDto[] Come { get; init; }
}

internal sealed class ScheduleEntryDto
{
    [JsonPropertyName("sde_sort")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Order { get; init; }

    [JsonPropertyName("sde_line1")]
    public string Line1 { get; init; }

    /// <summary>yyyy-MM-dd HH:mm:ss on 1900-01-01, 1900-01-02 after midnight.</summary>
    [JsonPropertyName("sde_start1")]
    public string Start1 { get; init; }

    [JsonPropertyName("sde_end1")]
    public string End1 { get; init; }

    [JsonPropertyName("sde_descr1")]
    public string Note1 { get; init; }

    [JsonPropertyName("sde_line2")]
    public string Line2 { get; init; }

    [JsonPropertyName("sde_start2")]
    public string Start2 { get; init; }

    [JsonPropertyName("sde_end2")]
    public string End2 { get; init; }

    [JsonPropertyName("sde_descr2")]
    public string Note2 { get; init; }
}

internal sealed class ArrivalDto
{
    [JsonPropertyName("route_code")]
    public string RouteCode { get; init; }

    [JsonPropertyName("veh_code")]
    public string VehicleCode { get; init; }

    [JsonPropertyName("btime2")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Time { get; set; }
}

#nullable restore
