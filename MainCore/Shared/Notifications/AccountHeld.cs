namespace MainCore.Shared.Notifications;

public record AccountHeld(AccountId AccountId, HoldReasonEnums Reason) : IAccountNotification;
