
namespace QuickBite.Domain.Common;

/// <summary>The thing asked for does not exist (404).</summary>
public class NotFoundException(string resource, Guid id) : Exception($"{resource} '{id}' was not found.");

/// <summary>The request clashes with the current state of the data (409).</summary>
public class ConflictException(string message) : Exception(message);

/// <summary>The request is well formed but a business rule blocks it (422).</summary>
public class BusinessRuleException(string message) : Exception(message);
