using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GameStoreApp.Models;

[Table("genres")]
public class Genre
{
    [Key]
    [Column("id_genre")]
    public int IdGenre { get; set; }

    [Required, MaxLength(100)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("description")]
    public string? Description { get; set; }

    public ICollection<Game> Games { get; set; } = new List<Game>();

    public override string ToString() => Name;
}

[Table("platforms")]
public class Platform
{
    [Key]
    [Column("id_platform")]
    public int IdPlatform { get; set; }

    [Required, MaxLength(100)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("description")]
    public string? Description { get; set; }

    public ICollection<Game> Games { get; set; } = new List<Game>();

    public override string ToString() => Name;
}

[Table("countries")]
public class Country
{
    [Key]
    [Column("id_country")]
    public int IdCountry { get; set; }

    [Required, MaxLength(100)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    public ICollection<Publisher> Publishers { get; set; } = new List<Publisher>();

    public override string ToString() => Name;
}

[Table("publishers")]
public class Publisher
{
    [Key]
    [Column("id_publisher")]
    public int IdPublisher { get; set; }

    [Required, MaxLength(150)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(150)]
    [Column("contact_person")]
    public string? ContactPerson { get; set; }

    [Column("id_country")]
    public int IdCountry { get; set; }

    [ForeignKey(nameof(IdCountry))]
    public Country? Country { get; set; }

    public ICollection<Game> Games { get; set; } = new List<Game>();

    public override string ToString() => Name;
}

[Table("games")]
public class Game
{
    [Key]
    [Column("id_game")]
    public int IdGame { get; set; }

    [Required, MaxLength(200)]
    [Column("title")]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    [Column("article")]
    public string Article { get; set; } = string.Empty;

    [Column("price")]
    public decimal Price { get; set; }

    [Required, MaxLength(10)]
    [Column("age_rating")]
    public string AgeRating { get; set; } = "12+";

    [Column("stock_quantity")]
    public int StockQuantity { get; set; }

    [Column("id_genre")]
    public int IdGenre { get; set; }

    [ForeignKey(nameof(IdGenre))]
    public Genre? Genre { get; set; }

    [Column("id_platform")]
    public int IdPlatform { get; set; }

    [ForeignKey(nameof(IdPlatform))]
    public Platform? Platform { get; set; }

    [Column("id_publisher")]
    public int IdPublisher { get; set; }

    [ForeignKey(nameof(IdPublisher))]
    public Publisher? Publisher { get; set; }

    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<OrderPosition> OrderPositions { get; set; } = new List<OrderPosition>();
}

[Table("customers")]
public class Customer
{
    [Key]
    [Column("id_customer")]
    public int IdCustomer { get; set; }

    [Required, MaxLength(150)]
    [Column("full_name")]
    public string FullName { get; set; } = string.Empty;

    [Column("birth_date")]
    public DateTime BirthDate { get; set; }

    [Required, MaxLength(150)]
    [Column("email")]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    [Column("phone")]
    public string Phone { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    [Column("password_hash")]
    public string PasswordHash { get; set; } = string.Empty;

    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}

[Table("reviews")]
public class Review
{
    [Key]
    [Column("id_review")]
    public int IdReview { get; set; }

    [Column("rating")]
    public int Rating { get; set; }

    [Column("review_text")]
    public string? ReviewText { get; set; }

    [Column("review_date")]
    public DateTime ReviewDate { get; set; } = DateTime.Now;

    [Column("id_customer")]
    public int IdCustomer { get; set; }

    [ForeignKey(nameof(IdCustomer))]
    public Customer? Customer { get; set; }

    [Column("id_game")]
    public int IdGame { get; set; }

    [ForeignKey(nameof(IdGame))]
    public Game? Game { get; set; }
}

[Table("employee_roles")]
public class EmployeeRole
{
    [Key]
    [Column("id_role")]
    public int IdRole { get; set; }

    [Required, MaxLength(50)]
    [Column("role_name")]
    public string RoleName { get; set; } = string.Empty;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();

    public override string ToString() => RoleName;
}

[Table("employees")]
public class Employee
{
    [Key]
    [Column("id_employee")]
    public int IdEmployee { get; set; }

    [Required, MaxLength(100)]
    [Column("last_name")]
    public string LastName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    [Column("first_name")]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(100)]
    [Column("middle_name")]
    public string? MiddleName { get; set; }

    [Required, MaxLength(150)]
    [Column("email")]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    [Column("password_hash")]
    public string PasswordHash { get; set; } = string.Empty;

    [Column("id_role")]
    public int IdRole { get; set; }

    [ForeignKey(nameof(IdRole))]
    public EmployeeRole? Role { get; set; }

    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<ReportRecord> Reports { get; set; } = new List<ReportRecord>();

    [NotMapped]
    public string FullName => string.IsNullOrWhiteSpace(MiddleName)
        ? $"{LastName} {FirstName}"
        : $"{LastName} {FirstName} {MiddleName}";

    [NotMapped]
    public bool IsBlocked => PasswordHash.StartsWith("[BLOCKED]:", StringComparison.Ordinal);

    [NotMapped]
    public string StatusDisplay => IsBlocked ? "Заблокирован" : "Активен";
}

[Table("order_statuses")]
public class OrderStatus
{
    [Key]
    [Column("id_order_status")]
    public int IdOrderStatus { get; set; }

    [Required, MaxLength(50)]
    [Column("status_name")]
    public string StatusName { get; set; } = string.Empty;

    public ICollection<Order> Orders { get; set; } = new List<Order>();

    public override string ToString() => StatusName;
}

[Table("payment_methods")]
public class PaymentMethod
{
    [Key]
    [Column("id_payment_method")]
    public int IdPaymentMethod { get; set; }

    [Required, MaxLength(50)]
    [Column("method_name")]
    public string MethodName { get; set; } = string.Empty;

    public ICollection<Order> Orders { get; set; } = new List<Order>();

    public override string ToString() => MethodName;
}

[Table("orders")]
public class Order
{
    [Key]
    [Column("id_order")]
    public int IdOrder { get; set; }

    [Required, MaxLength(50)]
    [Column("order_number")]
    public string OrderNumber { get; set; } = string.Empty;

    [Column("order_date")]
    public DateTime OrderDate { get; set; } = DateTime.Now;

    [Column("total_amount")]
    public decimal TotalAmount { get; set; }

    [Column("id_customer")]
    public int IdCustomer { get; set; }

    [ForeignKey(nameof(IdCustomer))]
    public Customer? Customer { get; set; }

    [Column("id_employee")]
    public int? IdEmployee { get; set; }

    [ForeignKey(nameof(IdEmployee))]
    public Employee? Employee { get; set; }

    [Column("id_order_status")]
    public int IdOrderStatus { get; set; }

    [ForeignKey(nameof(IdOrderStatus))]
    public OrderStatus? OrderStatus { get; set; }

    [Column("id_payment_method")]
    public int IdPaymentMethod { get; set; }

    [ForeignKey(nameof(IdPaymentMethod))]
    public PaymentMethod? PaymentMethod { get; set; }

    public ICollection<OrderPosition> Positions { get; set; } = new List<OrderPosition>();
}

[Table("order_positions")]
public class OrderPosition
{
    [Key]
    [Column("id_order_position")]
    public int IdOrderPosition { get; set; }

    [Column("quantity")]
    public int Quantity { get; set; }

    [Column("price")]
    public decimal Price { get; set; }

    [Column("id_game")]
    public int IdGame { get; set; }

    [ForeignKey(nameof(IdGame))]
    public Game? Game { get; set; }

    [Column("id_order")]
    public int IdOrder { get; set; }

    [ForeignKey(nameof(IdOrder))]
    public Order? Order { get; set; }

    [NotMapped]
    public decimal LineTotal => Quantity * Price;
}

[Table("reports")]
public class ReportRecord
{
    [Key]
    [Column("id_report")]
    public int IdReport { get; set; }

    [Required, MaxLength(100)]
    [Column("report_type")]
    public string ReportType { get; set; } = string.Empty;

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.Now;

    [Column("id_employee")]
    public int IdEmployee { get; set; }

    [ForeignKey(nameof(IdEmployee))]
    public Employee? Employee { get; set; }
}
