using System.Collections.Generic;
using Fusion;

namespace HollowLaws.Net.Fusion
{
    /// <summary>
    /// Byte messages between phones as Fusion static RPCs (no NetworkObject or prefab needed). Small reliable messages
    /// (events, commands, lobby, hello) use the reliable RPC channel, which keeps their order; per-tick inputs and digests
    /// use the unreliable one. Large payloads (keyframes) go through Runner.SendReliableDataToPlayer instead.
    /// The send buffers are cached per length: the woven RPC copies the array into its message during the call, so one
    /// array per size is reused and steady-state sending does not allocate.
    /// </summary>
    public sealed class FusionRelay : SimulationBehaviour
    {
        private static readonly Dictionary<int, byte[]> Exact = new Dictionary<int, byte[]>();

        internal static byte[] Buffer(byte[] data, int offset, int count)
        {
            if (!Exact.TryGetValue(count, out var b)) Exact[count] = b = new byte[count];
            System.Buffer.BlockCopy(data, offset, b, 0, count);
            return b;
        }

        [Rpc(Channel = RpcChannel.Reliable)]
        public static void RpcReliable(NetworkRunner runner, [RpcTarget] PlayerRef target, byte[] data, RpcInfo info = default)
        {
            FusionNetSession.Deliver(runner, info.Source, NetChannel.Reliable, data);
        }

        [Rpc(Channel = RpcChannel.Unreliable)]
        public static void RpcUnreliable(NetworkRunner runner, [RpcTarget] PlayerRef target, byte[] data, RpcInfo info = default)
        {
            FusionNetSession.Deliver(runner, info.Source, NetChannel.Unreliable, data);
        }
    }
}
