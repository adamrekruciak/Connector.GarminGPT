using System.IO.Compression;
using Dynastream.Fit;

namespace Connector.GarminGPT.Api.Integrations.Garmin;

public static class GarminFitFileParser
{
    public static IReadOnlyList<GarminLapDto> ParseLaps(Stream zipStream)
    {
        ArgumentNullException.ThrowIfNull(zipStream);

        try
        {
            using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read);

            var entry = archive.Entries.FirstOrDefault(
                e => e.Name.EndsWith(".fit", StringComparison.OrdinalIgnoreCase))
                ?? throw new GarminApiException("Garmin activity file does not contain a FIT file.");

            using var entryStream = entry.Open();
            using var fitStream = new MemoryStream();
            entryStream.CopyTo(fitStream);
            fitStream.Position = 0;

            return ReadLaps(fitStream);
        }
        catch (InvalidDataException exception)
        {
            throw new GarminApiException("Garmin activity file is not a valid ZIP archive.", exception);
        }
    }

    private static List<GarminLapDto> ReadLaps(Stream fitStream)
    {
        var decoder = new Decode();
        var listener = new FitListener();
        decoder.MesgEvent += listener.OnMesg;

        try
        {
            if (!decoder.IsFIT(fitStream))
                throw new GarminApiException("Garmin activity file is not a FIT file.");

            fitStream.Position = 0;
            decoder.Read(fitStream);
        }
        catch (FitException exception)
        {
            throw new GarminApiException("Garmin activity file could not be read.", exception);
        }

        var messages = listener.FitMessages;
        var cadenceMultiplier = IsFootSport(messages.SessionMesgs.FirstOrDefault()?.GetSport()) ? 2 : 1;

        return messages.LapMesgs
            .Where(lap => lap.GetTotalTimerTime() is > 1)
            .Select((lap, index) => ToLap(lap, index + 1, cadenceMultiplier))
            .ToList();
    }

    private static bool IsFootSport(Sport? sport) =>
        sport is Sport.Running or Sport.Walking or Sport.Hiking;

    private static GarminLapDto ToLap(LapMesg lap, int number, int cadenceMultiplier) => new(
        Number: number,
        Distance: lap.GetTotalDistance() ?? 0,
        Duration: lap.GetTotalTimerTime() ?? 0,
        AverageSpeed: lap.GetEnhancedAvgSpeed() ?? lap.GetAvgSpeed(),
        AverageHR: lap.GetAvgHeartRate(),
        MaxHR: lap.GetMaxHeartRate(),
        AverageCadence: ToCadence(lap.GetAvgCadence(), lap.GetAvgFractionalCadence(), cadenceMultiplier),
        ElevationGain: lap.GetTotalAscent());

    private static double? ToCadence(byte? cadence, float? fractionalCadence, int multiplier) =>
        cadence is null ? null : Math.Round((cadence.Value + (fractionalCadence ?? 0)) * multiplier, 1);
}
