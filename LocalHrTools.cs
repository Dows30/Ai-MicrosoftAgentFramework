using System.ComponentModel;
using Microsoft.Extensions.AI;

namespace HrConsoleBot;

public class LocalHrTools
{
    [Description("Get leave records for a specific employee. Use this when the user asks about their leave history or status. When asking for Employee ID strictly receives INT only")]
    public string GetLeaveRecords(int employeeId)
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
    public string GetLeaveBalance(int employeeId)
    {
        // Mock data for testing
        if (employeeId == 101)
        {
            return "Leave balance summary for John Doe (ID: 101):\n" +
                   "Type:Sick Leave | Year:2024 | Allocated:15 | Used:2 | Remaining:13\n" +
                   "Type:Vacation | Year:2024 | Allocated:20 | Used:5 | Remaining:15";
        }

        return $"Employee ID {employeeId} not found in the local test database.";
    }


}
