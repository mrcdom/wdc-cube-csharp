using System.Diagnostics.Metrics;

namespace Wdc.Cube.Remote.Server;

/// <summary>
/// The instruments of the remote views host, on the meter <see cref="MeterName"/>:
/// <list type="bullet">
/// <item><c>wdc.remote.sessions</c>: sessions alive now.</item>
/// <item><c>wdc.remote.message.duration</c>: how long a client message took to read and answer, in seconds, by
/// <c>outcome</c> (<c>ok</c>, <c>failed</c>).</item>
/// </list>
/// </summary>
public static class RemoteServerMetrics
{
    /// <summary>The name of the meter, to subscribe to it.</summary>
    public const string MeterName = "Wdc.Cube.Remote.Server";

    internal sealed class Instruments
    {
        private readonly UpDownCounter<long> _sessions;
        private readonly Histogram<double> _messages;

        public Instruments(IMeterFactory? factory)
        {
            var meter = factory?.Create(MeterName) ?? new Meter(MeterName);
            _sessions = meter.CreateUpDownCounter<long>("wdc.remote.sessions", description: "Remote sessions alive.");
            _messages = meter.CreateHistogram<double>("wdc.remote.message.duration", unit: "s",
                description: "Time to read and answer a client message.");
        }

        public void SessionStarted() => _sessions.Add(1);

        public void SessionEnded() => _sessions.Add(-1);

        public void Message(TimeSpan elapsed, bool failed) =>
            _messages.Record(elapsed.TotalSeconds, new KeyValuePair<string, object?>("outcome", failed ? "failed" : "ok"));
    }
}
