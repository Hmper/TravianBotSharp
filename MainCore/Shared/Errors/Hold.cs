namespace MainCore.Shared.Errors;

/// <summary>The account must stop and stay stopped until the user looks at it.</summary>
public sealed class Hold : Error
{
    private Hold(HoldReasonEnums reason) : base(reason.GetMessage())
    {
        Reason = reason;
    }

    public HoldReasonEnums Reason { get; }

    public static Result Error(HoldReasonEnums reason) => new Hold(reason);
}
