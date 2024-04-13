using EasyHook;
using static EasyHook.RemoteHooking;

namespace LCGoLOverlayProcess.Public
{
    public class InjectionEntryPoint : IEntryPoint
    {
        private EntryPoint _entryPoint;


        /// <summary>
        /// The steps run upon creation, but before injection.
        /// 
        /// The parameters for Run and the Constructor must be the same.
        /// </summary>
        /// <param name="context">Some context information about the environment in which this method is invoked.</param>
        /// <param name="channelName">The IPC Channel Name for communication.</param>
        /// <param name="lcGoLProcessId">The LCGoL Process Id.</param>
        public InjectionEntryPoint(IContext context, string channelName, int lcGoLProcessId)
        {
            _entryPoint = new EntryPoint(context, channelName, lcGoLProcessId);
        }

        /// <summary>
        /// Run immediately after injection.
        /// Will be run in its own thread (I think), but under the target executable.
        /// 
        /// The parameters for Run and the Constructor must be the same.
        /// </summary>
        /// <param name="context">Some context information about the environment in which this method is invoked.</param>
        /// <param name="channelName">The IPC Channel Name for communication.</param>
        /// <param name="lcGoLProcessId">The LCGoL Process Id.</param>
        public void Run(IContext context, string channelName, int lcGoLProcessId)
        {
            _entryPoint.Run(context, channelName, lcGoLProcessId);
        }
    }
}
