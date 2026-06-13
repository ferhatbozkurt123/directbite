namespace DirectBite.Shared.Contracts.Enums;

/// <summary>
/// Supported payment methods for the DirectBite P2P delivery system.
/// All payments are processed offline at the door to maintain decentralization.
/// </summary>
public enum PaymentMethod
{
    /// <summary>Cash payment upon delivery.</summary>
    CashAtDoor = 0,

    /// <summary>POS terminal payment upon delivery.</summary>
    POSAtDoor = 1
}
