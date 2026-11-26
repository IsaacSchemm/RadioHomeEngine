using Microsoft.AspNetCore.Mvc;
using RadioHomeEngine.AspNetCore.Models;

namespace RadioHomeEngine.AspNetCore.Controllers
{
    public class RadioController : Controller
    {
        public IActionResult Index()
        {
            var channels = StreamRepository.getCurrentChannels()
                .Select(c => c.ChannelListing)
                .OrderBy(c => c.ChannelNumber)
                .ToList();

            var model = new RadioIndexModel
            {
                Channels = [.. channels]
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> PlayOn(int num, string macAddress)
        {
            var playerConnection = PlayerConnections.GetAll()
                .FirstOrDefault(player => player.MacAddress == macAddress);

            if (playerConnection != null)
                await AtomicActions.performActionAsync(
                    playerConnection.Player,
                    AtomicAction.NewPlayChannel(num, PlaylistPosition.Now));

            return Accepted();
        }

        [HttpPost]
        public async Task<IActionResult> PlayOnZero(int num, CancellationToken cancellationToken)
        {
            var channel = StreamRepository.getCurrentChannels()
                .FirstOrDefault(ch => ch.ChannelListing.ChannelNumber == num);

            if (channel == null)
                return NotFound();

            var target = StreamRepository.silence;

            await target.InterruptAsync(channel.RootFactory);

            //return RedirectToAction(nameof(ViewChannel), new { num = target.ChannelListing.ChannelNumber });
            return NoContent();
        }

        [HttpPost]
        public async Task<IActionResult> PopZero()
        {
            var target = StreamRepository.silence;

            await target.ClearCurrentInterruptionAsync();

            //return RedirectToAction(nameof(ViewChannel), new { num = target.ChannelListing.ChannelNumber });
            return NoContent();
        }

        public async Task<IActionResult> ViewChannel(int num, CancellationToken cancellationToken)
        {
            var info = await StreamRepository.getChannelListingAndProgramInformationAsync(num, cancellationToken);

            await StreamRepository.waitForSegmentsAsync(num, cancellationToken);

            var nextUp = await info.stack
                .ToAsyncEnumerable()
                .Select(async (infoSource, ct) => await infoSource.GetCurrentProgramInformationAsync(ct))
                .ToListAsync(cancellationToken);

            return View(new NowPlayingModel
            {
                Channel = info.channelListing,
                NextUp = [.. nextUp],
                ProgramInformation = info.programInformation,
                Players = PlayerConnections.GetAll()
            });
        }
    }
}
