namespace DeadOpsArcade3D.Tests.Tools;

/// <summary>Data of the theories</summary>
public static class ClientTypes
{
    /// <summary>Every type</summary>
    public static TheoryData<ClientType> All
    {
        get
        {
            TheoryData<ClientType> data = new();
            foreach (ClientType type in Enum.GetValues<ClientType>()) data.Add(type);
            return data;
        }
    }

    /// <summary>Every type with every type, in both orders</summary>
    public static TheoryData<ClientType, ClientType> Pairs
    {
        get
        {
            TheoryData<ClientType, ClientType> data = new();
            foreach (ClientType first in Enum.GetValues<ClientType>())
            foreach (ClientType second in Enum.GetValues<ClientType>())
                data.Add(first, second);
            return data;
        }
    }
}
