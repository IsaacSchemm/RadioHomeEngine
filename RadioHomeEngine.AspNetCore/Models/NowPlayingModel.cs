using Microsoft.FSharp.Collections;

namespace RadioHomeEngine.AspNetCore.Models
{
    public record NowPlayingModel
    {
        public required ChannelListing Channel { get; init; }
        public required FSharpList<ProgramInformation> NextUp { get; init; }
        public required ProgramInformation? ProgramInformation { get; init; }
        public required FSharpList<PlayerConnection> Players { get; init; }
    }
}
