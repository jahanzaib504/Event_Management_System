using System;
using System.Collections.Generic;

namespace Backend.Domain.Models;

public partial class Ticket
{
    public int Id { get; set; }

    public int EventId { get; set; }

    public string Name { get; set; } = null!;

    public decimal Price { get; set; }

    public int QuantityAvailable { get; set; }

    public DateTime? SalesStartTime { get; set; }

    public DateTime? SalesEndTime { get; set; }

    public DateTime CreatedAt { get; set; }

    public int? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public virtual Event Event { get; set; } = null!;

    public virtual ICollection<Registration> Registrations { get; set; } = new List<Registration>();
}
