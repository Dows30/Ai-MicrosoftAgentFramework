using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using HrConsoleBot.Data;

namespace HrConsoleBot.Agents;

public class HrAgent
{
    private readonly string _connectionString;
    public ChatClientAgent Agent { get; }

    public HrAgent(IChatClient client, string connectionString)
    {
        _connectionString = connectionString;
        Agent = new ChatClientAgent(client,
            name: "HR_Agent",
            instructions: "You are an expert HR assistant. Answer questions about leave balances and employee information using your tools.",
            tools: [
                AIFunctionFactory.Create(GetLeaveBalance),
                AIFunctionFactory.Create(GetEmployeeInfo),
                AIFunctionFactory.Create(GetHolidayCalendar),
                AIFunctionFactory.Create(GetDepartmentList),
                AIFunctionFactory.Create(GetLeaveRecords),
            ]);
    }

    [Description("Get the leave balance for a specific employee.")]
    public async Task<string> GetLeaveBalance([Description("The Employee ID")] int employeeId)
    {
        try
        {
            using var context = new HrDbContext(_connectionString);
            
            var query = from h in context.LeaveHeaders
                        join d in context.LeaveDetails on h.LeaveTranHeaderID equals d.LeaveTranHeaderID
                        join t in context.LeaveTypes on d.LeaveTypeCode equals t.LeaveTypeCode
                        where h.EmployeeID == employeeId
                        orderby h.FiscalYear descending
                        select new
                        {
                            h.FiscalYear,
                            t.LeaveTypeDesc,
                            d.YTDBalance,
                            d.YTDUsed,
                            d.EndingBalance
                        };

            var results = await query.AsNoTracking().ToListAsync();

            if (!results.Any())
                return $"No leave records found for Employee ID {employeeId}.";

            string summary = $"--- Leave Balance for ID: {employeeId} ---\n";

            foreach (var row in results)
            {
                summary += $"Year: {row.FiscalYear} | Type: {row.LeaveTypeDesc} | " +
                           $"Allocated: {row.YTDBalance} | Used: {row.YTDUsed} | " +
                           $"Remaining: {row.EndingBalance}\n";
            }
            return summary;
        }
        catch (Exception ex)
        {
            return $"Database Error (Table Join): {ex.Message}";
        }
    }

    [Description("Get comprehensive employee details. Use this when the user asks about an employee's information, status, position, or personal details.")]
    public async Task<string> GetEmployeeInfo(
        [Description("The employee's ID or Name to search for")] string searchQuery,
        [Description("Optional: Specify 'Position' if the user only wants the position. Otherwise, leave blank for all details.")] string fieldRequested = "")
    {
        try
        {
            using var context = new HrDbContext(_connectionString);
            
            var query = from e in context.Employees
                        join p in context.Positions on e.PositionCode equals p.PositionCode into ps
                        from p in ps.DefaultIfEmpty()
                        join d in context.Departments on e.DepartmentCode equals d.DepartmentCode into ds
                        from d in ds.DefaultIfEmpty()
                        select new
                        {
                            e.EmployeeID,
                            e.Firstname,
                            e.Lastname,
                            e.EmployeeName,
                            Position = p != null ? p.Position : "N/A",
                            Department = d != null ? d.DepartmentDesc : "N/A",
                            e.StatusCode,
                            e.MobileNo,
                            e.EmailAddress
                        };

            object? employee = null;

            if (int.TryParse(searchQuery, out int id))
            {
                employee = await query.AsNoTracking().FirstOrDefaultAsync(e => e.EmployeeID == id);
            }
            else
            {
                employee = await query.AsNoTracking().FirstOrDefaultAsync(e => e.Firstname.Contains(searchQuery) || e.Lastname.Contains(searchQuery));
            }

            if (employee == null)
                return $"No employee found matching '{searchQuery}'.";

            var empType = employee.GetType();
            string empName = empType.GetProperty("EmployeeName")?.GetValue(employee)?.ToString() ?? "Unknown";

            if (!string.IsNullOrWhiteSpace(fieldRequested))
            {
                var property = empType.GetProperty(fieldRequested, System.Reflection.BindingFlags.IgnoreCase | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (property != null)
                {
                    return $"{empName}'s {property.Name}: {property.GetValue(employee)}";
                }
            }

            return $"--- Employee Details for {empName} ---\n" +
                   $"ID: {empType.GetProperty("EmployeeID")?.GetValue(employee)}\n" +
                   $"Position: {empType.GetProperty("Position")?.GetValue(employee)}\n" +
                   $"Department: {empType.GetProperty("Department")?.GetValue(employee)}\n" +
                   $"Status: {empType.GetProperty("StatusCode")?.GetValue(employee)}\n" +
                   $"Mobile: {empType.GetProperty("MobileNo")?.GetValue(employee)}\n" +
                   $"Email: {empType.GetProperty("EmailAddress")?.GetValue(employee)}";
        }
        catch (Exception ex)
        {
            return $"Database Error (Table Join): {ex.Message}";
        }
    }

    [Description("Gets employee leave history by ID.")]
    public string GetLeaveRecords([Description("Leave")] int employeeId)
    {
        if (employeeId == 101)
        {
            return "Found 2 leave record(s):\n" +
                   "LeaveID:501 | Type:Sick Leave | 2024-05-01 to 2024-05-02 | Days:2 | Status:Approved | Paid:True\n" +
                   "LeaveID:505 | Type:Vacation | 2024-06-10 to 2024-06-15 | Days:5 | Status:Pending | Paid:True";
        }
        return $"No records found for employee {employeeId} in the local test database.";
    }

    [Description("Get upcoming company holidays and public holidays for the year 2024.")]
    public string GetHolidayCalendar()
    {
        return "Upcoming Holidays (2024):\n" +
               "- Dec 25: Christmas Day (Public Holiday)\n" +
               "- Dec 30: Rizal Day (Regular Holiday)\n" +
               "- Dec 31: Last Day of the Year (Special Non-working)";
    }

    [Description("Get a list of all company departments.")]
    public string GetDepartmentList()
    {
        return "Company Departments:\n" +
               "- Information Technology\n" +
               "- Human Resources\n" +
               "- Finance\n" +
               "- Operations\n" +
               "- Marketing";
    }

}
