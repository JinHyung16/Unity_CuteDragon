namespace Game.Core
{
    public static class ArtPath
    {
        public static string FromAddress(string address)
        {
            if (string.IsNullOrEmpty(address))
            {
                return null;
            }
            if (address.StartsWith(ArtAddress.AddressPrefix))
            {
                return address.Substring(ArtAddress.AddressPrefix.Length);
            }
            return address;
        }

        public static string Frame(string directory, string prefix, int frame)
        {
            if (string.IsNullOrEmpty(prefix))
            {
                return null;
            }
            var name = prefix + "_" + Pad3(frame);
            return string.IsNullOrEmpty(directory) ? name : directory + "/" + name;
        }

        public static string Combine(string directory, string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }
            return string.IsNullOrEmpty(directory) ? name : directory + "/" + name;
        }

        public static string Pad3(int value)
        {
            return value.ToString("000");
        }

    }
}
