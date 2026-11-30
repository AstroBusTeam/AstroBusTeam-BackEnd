using AstroBusTeamBackEnd.Fleet.Domain.Model.Commands;
using AstroBusTeamBackEnd.Fleet.Domain.Model.ValueObjects;
using AstroBusTeamBackEnd.Shared.Domain.Model;

namespace AstroBusTeamBackEnd.Fleet.Domain.Model.Aggregates;

/// <summary>
///     Represents the assignment of a driver and a vehicle to a route
/// </summary>
/// <remarks>
///     <see cref="ActiveDriverId"/> and <see cref="ActiveVehicleId"/> are only filled while the assignment is
///     active. A unique index over them guarantees that a driver or a vehicle has a single active assignment.
/// </remarks>
public partial class Assignment
{
    /// <summary>
    ///     Required by Entity Framework Core.
    /// </summary>
    protected Assignment()
    {
        Status = null!;
    }

    /// <summary>
    ///     Creates an assignment from a command.
    /// </summary>
    /// <param name="command">The command with the assignment data.</param>
    public Assignment(CreateAssignmentCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        DriverId = command.DriverId;
        VehicleId = command.VehicleId;
        RouteId = command.RouteId;
        StartTime = command.StartTime;
        ValidFrom = command.ValidFrom;
        ValidTo = command.ValidTo;
        Status = command.Status;
        AssignedBy = command.AssignedBy;
        SyncActiveKeys();
        Validate();
    }

    /// <summary>
    ///     Gets the identifier.
    /// </summary>
    public int Id { get; private set; }

    /// <summary>
    ///     Gets the identifier of the driver.
    /// </summary>
    public int DriverId { get; private set; }

    /// <summary>
    ///     Gets the identifier of the vehicle.
    /// </summary>
    public int VehicleId { get; private set; }

    /// <summary>
    ///     Gets the identifier of the route.
    /// </summary>
    public int RouteId { get; private set; }

    /// <summary>
    ///     Gets the daily start time.
    /// </summary>
    public TimeOnly StartTime { get; private set; }

    /// <summary>
    ///     Gets the first day the assignment is valid.
    /// </summary>
    public DateOnly ValidFrom { get; private set; }

    /// <summary>
    ///     Gets the last day the assignment is valid, if it has an end.
    /// </summary>
    public DateOnly? ValidTo { get; private set; }

    /// <summary>
    ///     Gets the status.
    /// </summary>
    public AssignmentStatus Status { get; private set; }

    /// <summary>
    ///     Gets the identifier of the user who made the assignment.
    /// </summary>
    public int? AssignedBy { get; private set; }

    /// <summary>
    ///     Gets the driver identifier while the assignment is active, otherwise null.
    /// </summary>
    public int? ActiveDriverId { get; private set; }

    /// <summary>
    ///     Gets the vehicle identifier while the assignment is active, otherwise null.
    /// </summary>
    public int? ActiveVehicleId { get; private set; }

    /// <summary>
    ///     Updates the status and the end date of the assignment from a command.
    /// </summary>
    /// <param name="command">The command with the new data.</param>
    public void Update(UpdateAssignmentCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        Status = command.Status;
        ValidTo = command.ValidTo;
        SyncActiveKeys();
        Validate();
    }

    /// <summary>
    ///     Copies <see cref="DriverId" /> and <see cref="VehicleId" /> into <see cref="ActiveDriverId" /> and
    ///     <see cref="ActiveVehicleId" /> while the assignment is active, and clears them otherwise.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Business rule: a driver and a vehicle can each have only one active assignment at a time, while
    ///         any number of inactive (historical) assignments is allowed.
    ///     </para>
    ///     <para>
    ///         The database enforces this rule with a unique index on <c>active_driver_id</c> and another on
    ///         <c>active_vehicle_id</c> (see the Fleet <c>ModelBuilderExtensions</c>). A unique index on
    ///         <c>driver_id</c> would also block the historical rows, but MySQL allows any number of <c>NULL</c>
    ///         values in a unique index. Since an inactive assignment stores <c>NULL</c> in these columns, only the
    ///         active row takes part in the uniqueness check.
    ///     </para>
    ///     <para>
    ///         The command service already checks for an existing active assignment before saving, but two
    ///         concurrent requests can both pass that check. The unique index is the guard that rejects the second
    ///         one (duplicate key error 1062).
    ///     </para>
    ///     <para>
    ///         Every change to <see cref="Status" /> must call this method; otherwise these columns drift out of
    ///         sync with the status. Do not remove these properties as "redundant": they exist only for the index.
    ///     </para>
    /// </remarks>
    private void SyncActiveKeys()
    {
        // Active: the row takes part in the unique index and blocks a second active assignment.
        // Inactive: NULL frees the driver and the vehicle for a new assignment.
        ActiveDriverId = Status.IsActive ? DriverId : null;
        ActiveVehicleId = Status.IsActive ? VehicleId : null;
    }

    private void Validate()
    {
        Guard.AtLeast(DriverId, 1, nameof(DriverId));
        Guard.AtLeast(VehicleId, 1, nameof(VehicleId));
        Guard.AtLeast(RouteId, 1, nameof(RouteId));
        if (AssignedBy is not null) Guard.AtLeast(AssignedBy.Value, 1, nameof(AssignedBy));
        if (ValidTo is not null && ValidTo < ValidFrom)
            throw new ArgumentException("ValidTo cannot be earlier than ValidFrom.", nameof(ValidTo));
    }
}
