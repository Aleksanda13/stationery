using System;
using System.Collections.Generic;

namespace stationery2.Models;

public partial class ItemOrder
{
    public int OrderId { get; set; }

    public int ProductId { get; set; }

    public int Count { get; set; }

    public virtual Order Order { get; set; } = null!;

    public virtual Product Product { get; set; } = null!;
}
