using System;
using System.Collections.Generic;

namespace stationery2.Models;

public partial class Order
{
    public int OrderId { get; set; }

    public int ClientId { get; set; }

    public DateOnly CreateDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public int StatusId { get; set; }

    public decimal Cost { get; set; }

    public virtual User Client { get; set; } = null!;

    public virtual ICollection<ItemOrder> ItemOrders { get; set; } = new List<ItemOrder>();

    public virtual Status Status { get; set; } = null!;
}
