using Grpc.Core;
using SensorNetwork;

namespace SensorServer.Services;
// бам бам
public class SensorServiceImpl : SensorService.SensorServiceBase
{
    private class SensorStats
    {
        public double Sum { get; set; }
        public int Count { get; set; }
        public double Max { get; set; } = double.MinValue;
    }

    public override async Task<StatisticsResponse> SendSensorData(
        IAsyncStreamReader<SensorData> requestStream,
        ServerCallContext context)
    {
        var stats = new Dictionary<int, SensorStats>();
        int totalPoints = 0;
        double globalMax = double.MinValue;

        while (await requestStream.MoveNext())
        {
            var data = requestStream.Current;
            int id = data.SensorId;
            double value = data.Value;

            if (!stats.TryGetValue(id, out var sensorStat))
            {
                sensorStat = new SensorStats();
                stats[id] = sensorStat;
            }

            sensorStat.Sum += value;
            sensorStat.Count++;
            totalPoints++;
            if (value > sensorStat.Max) sensorStat.Max = value;
            if (value > globalMax) globalMax = value;
        }

        var response = new StatisticsResponse
        {
            TotalPoints = totalPoints,
            MaxValue = globalMax == double.MinValue ? 0 : globalMax
        };
        foreach (var kv in stats)
            response.Averages[kv.Key] = kv.Value.Sum / kv.Value.Count;

        return response;
    }
}