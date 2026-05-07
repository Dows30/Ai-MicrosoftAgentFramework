using Dapper;
using Microsoft.Data.SqlClient;
using System.ComponentModel;
using System.Data;

namespace HrConsoleBot;

public class DBHrTools
{
    private readonly string _connectionString;

    public DBHrTools(string connectionString)
    {
        _connectionString = connectionString;
    }

    [Description("Get comprehensive employee details. Use this when the user asks about an employee's information, status, position, or personal details.")]
    public async Task<string> GetEmployeeInfo(
        [Description("The employee's ID or Name to search for")] string searchQuery,
        [Description("Optional: Specify 'Position' if the user only wants the position. Otherwise, leave blank for all details.")] string fieldRequested = "")
    {
        using var connection = new SqlConnection(_connectionString);

        // Build the WHERE clause. If searchQuery is numeric, assume EmployeeID, else EmployeeName.
        string whereClause = int.TryParse(searchQuery, out int id)
            ? $"WHERE EmployeeID = {id}"
            : $"WHERE EmployeeName LIKE '%{searchQuery}%'";

        // The stored procedure 'Get_Items' expects a SQL statement fragment (Table/View + WHERE clause)
        var parameters = new { SQLStatement = $"Web_vwGet_MstEmployee {whereClause}" };

        try
        {
            var results = await connection.QueryAsync("Get_Items", parameters, commandType: CommandType.StoredProcedure);
            var employee = results.FirstOrDefault();

            if (employee == null)
                return $"No employee found matching '{searchQuery}'.";

            var employeeDict = (IDictionary<string, object>)employee;

            // Check if specific field is requested (e.g., 'Position')
            if (!string.IsNullOrWhiteSpace(fieldRequested))
            {
                var key = employeeDict.Keys.FirstOrDefault(k => k.Equals(fieldRequested, StringComparison.OrdinalIgnoreCase));
                if (key != null)
                {
                    return $"{employeeDict["EmployeeName"]}'s {key}: {employeeDict[key]}";
                }
            }

            // Return all non-null fields
            var details = employeeDict
                .Where(kvp => kvp.Value != null && !string.IsNullOrWhiteSpace(kvp.Value.ToString()))
                .Select(kvp => $"{kvp.Key}: {kvp.Value}");

            return $"--- Employee Details for {employeeDict["EmployeeName"]} ---\n" + string.Join("\n", details);
        }
        catch (Exception ex)
        {
            return $"Database Error: {ex.Message}";
        }
    }

    [Description("Get the leave balance for a specific employee.")]
    public async Task<string> GetLeaveBalance([Description("The Employee ID")] int employeeId)
    {
        using var connection = new SqlConnection(_connectionString);
        var parameters = new { SQLStatement = $"web_vwGet_LeaveBalance WHERE EmployeeID = {employeeId}" };
        try
        {
            var results = await connection.QueryAsync("Get_Items", parameters, commandType: CommandType.StoredProcedure);
            if (!results.Any())
                return $"No leave records found for Employee ID {employeeId}.";
            // Get the name from the first row
            string empName = results.First().EmployeeName;
            string summary = $"--- Leave Balance for {empName} (ID: {employeeId}) ---\n";
            // Sort results by Year (Newest first) so the AI sees current data first
            var sortedResults = results.OrderByDescending(r => r.FiscalYear);
            foreach (var row in sortedResults)
            {
                summary += $"Year: {row.FiscalYear} | Type: {row.LeaveTypeDesc} | " +
                           $"Allocated: {row.YTDBalance} | Used: {row.TotalUsed} | " +
                           $"Remaining: {row.GTotalBalance}\n";
            }
            return summary;
        }
        catch (Exception ex)
        {
            return $"Database Error: {ex.Message}";
        }
    }
}