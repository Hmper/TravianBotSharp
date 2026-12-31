namespace MainCore.Shared.Notifications;

public record UsageModified(AccountId AccountId) : IAccountNotification;
