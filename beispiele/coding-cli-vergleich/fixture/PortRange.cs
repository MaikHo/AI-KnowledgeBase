namespace CodingCliFixture;

public readonly record struct PortRange(int Lower, int Upper)
{
    public bool Contains(int port) => port > Lower && port < Upper;
}
