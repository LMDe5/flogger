using System;
using System.Collections.Generic;
using System.Text;
using XProtocol.Serializator;

namespace XProtocol
{
    public class XPacketHotDog
    {
        [XField(1)]
        public int MagicHandHot;
        [XField(2)]
        public int MagicHandDog;
    }
}
