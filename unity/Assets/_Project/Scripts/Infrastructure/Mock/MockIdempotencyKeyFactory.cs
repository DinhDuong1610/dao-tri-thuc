using System;
using System.Buffers.Binary;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Common;

namespace DaoTriThuc.Infrastructure.Mock
{
    public sealed class MockIdempotencyKeyFactory : IIdempotencyKeyFactory
    {
        private readonly IRandom _random;
        private readonly object _gate = new object();

        public MockIdempotencyKeyFactory(IRandom random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public string NewKey()
        {
            Span<byte> bytes = stackalloc byte[16];
            lock (_gate)
            {
                for (int offset = 0; offset < bytes.Length; offset += sizeof(uint))
                {
                    BinaryPrimitives.WriteUInt32BigEndian(bytes.Slice(offset), _random.NextUInt());
                }
            }

            bytes[6] = (byte)((bytes[6] & 0x0f) | 0x40);
            bytes[8] = (byte)((bytes[8] & 0x3f) | 0x80);
            return new Guid(BinaryPrimitives.ReadInt32BigEndian(bytes), BinaryPrimitives.ReadInt16BigEndian(bytes.Slice(4)),
                BinaryPrimitives.ReadInt16BigEndian(bytes.Slice(6)), bytes.Slice(8).ToArray()).ToString("D");
        }
    }
}
