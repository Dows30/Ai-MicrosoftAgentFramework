using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HrConsoleBot.Data;

[Table("mst_Employee")]
public class MstEmployee
{
    [Key]
    public decimal EmployeeID { get; set; }
    public string Lastname { get; set; } = string.Empty;
    public string Firstname { get; set; } = string.Empty;
    public string? Middlename { get; set; }
    public int? PositionCode { get; set; }
    public int? DepartmentCode { get; set; }
    public string? StatusCode { get; set; }
    public string? MobileNo { get; set; }
    public string? EmailAddress { get; set; }

    [NotMapped]
    public string EmployeeName => $"{Firstname} {Lastname}".Trim();
}

[Table("ref_Position")]
public class RefPosition
{
    [Key]
    public int PositionCode { get; set; }
    public string? Position { get; set; }
}

[Table("ref_Department")]
public class RefDepartment
{
    [Key]
    public int DepartmentCode { get; set; }
    public string? DepartmentDesc { get; set; }
}

[Table("LeaveBalanceHeader")]
public class LeaveBalanceHeader
{
    [Key]
    public int LeaveTranHeaderID { get; set; }
    public decimal EmployeeID { get; set; }
    public int FiscalYear { get; set; }
}

[Table("LeaveBalanceDetails")]
public class LeaveBalanceDetail
{
    [Key]
    public int LeaveTranDetailsID { get; set; }
    public int LeaveTranHeaderID { get; set; }
    public string LeaveTypeCode { get; set; } = string.Empty;
    public decimal YTDBalance { get; set; }
    public decimal YTDUsed { get; set; }
    public decimal EndingBalance { get; set; }
}

[Table("ref_LeaveTypeCode")]
public class RefLeaveType
{
    [Key]
    public string LeaveTypeCode { get; set; } = string.Empty;
    public string? LeaveTypeDesc { get; set; }
}
