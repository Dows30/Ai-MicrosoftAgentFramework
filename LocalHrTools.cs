using System.ComponentModel;
using Microsoft.Extensions.AI;

namespace HrConsoleBot;

public class LocalHrTools
{
    [Description("Gets employee leave history by ID.")]
    public string GetLeaveRecords([Description ("Leave")]int employeeId)
    {
        // Mock data for testing without API
        if (employeeId == 101)
        {
            return "Found 2 leave record(s):\n" +
                   "LeaveID:501 | Type:Sick Leave | 2024-05-01 to 2024-05-02 | Days:2 | Status:Approved | Paid:True\n" +
                   "LeaveID:505 | Type:Vacation | 2024-06-10 to 2024-06-15 | Days:5 | Status:Pending | Paid:True";
        }
        
        return $"No records found for employee {employeeId} in the local test database.";
    }

    [Description("Get the leave balance for a specific employee. Use this when the user asks about remaining leave days. When asking for Employee ID strictly receives INT only")]
    public string GetLeaveBalance([Description ("Leave Balance")]int employeeId)
    {
        
        if (employeeId == 101)
        {
            return "Leave balance summary for John Doe (ID: 101):\n" +
                   "Type:Sick Leave | Year:2024 | Allocated:15 | Used:2 | Remaining:13\n" +
                   "Type:Vacation | Year:2024 | Allocated:20 | Used:5 | Remaining:15";
        }

        return $"Employee ID {employeeId} not found in the local test database.";
    }

    [Description("Get comprehensive employee details. Use this when the user asks about an employee's information, status, position, or personal details.")]
    public string GetEmployeeInfo(
        [Description("The employee's ID or Name to search for")] string searchQuery,
        [Description("Optional: Specify 'Position' if the user only wants the position. Otherwise, leave blank for all details.")] string fieldRequested = "")
    {
        // Mock data for local testing
        if (searchQuery.Contains("John") || searchQuery == "101")
        {
            var details = new Dictionary<string, string>
            {
                { "EmployeeID", "101" },
                { "EmployeeName", "John Doe" },
                { "Position", "Software Engineer" },
                { "Department", "Information Technology" },
                { "StatusCode", "Active" },
                { "MobileNo", "09123456789" },
                { "EmailAddress", "john.doe@example.com" }
            };

            if (!string.IsNullOrWhiteSpace(fieldRequested))
            {
                var key = details.Keys.FirstOrDefault(k => k.Equals(fieldRequested, StringComparison.OrdinalIgnoreCase));
                if (key != null)
                {
                    return $"{details["EmployeeName"]}'s {key}: {details[key]}";
                }
            }

            var summary = string.Join("\n", details.Select(kvp => $"{kvp.Key}: {kvp.Value}"));
            return $"--- Employee Details for John Doe (ID: 101) ---\n" + summary;
        }

        return $"No employee found matching '{searchQuery}' in the local test database.";
    }
}
