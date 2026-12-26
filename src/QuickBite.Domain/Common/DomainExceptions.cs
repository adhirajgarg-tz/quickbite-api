namespace QuickBite.Domain.Common;

/// <summary>An expected failure that the caller can be told about.</summary>
public abstract class DomainException(string message) : Exception(message);

/// <summary>The thing asked for does not exist (404).</summary>
public class NotFoundException(string resource, Guid id) : DomainException($"{resource} '{id}' was not found.");

/// <summary>The request clashes with the current state (409).</summary>
public class ConflictException(string message) : DomainException(message);

/// <summary>The request is well formed but a business rule blocks it (422).</summary>
public class BusinessRuleException(string message) : DomainException(message);
