using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.IO;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.ComponentModel;

namespace EmployeeAttendanceApp
{
    public partial class Form1 : Form
    {
        // Data structures for attendance tracking
        private List<Employee> employees = new List<Employee>();
        private List<AttendanceRecord> attendanceRecords = new List<AttendanceRecord>();

        // Current selected employee
        private Employee selectedEmployee = null;
        private Dictionary<string, DateTime> activeCheckIns = new Dictionary<string, DateTime>();

        private static readonly iTextSharp.text.BaseColor DARK_BLUE = new iTextSharp.text.BaseColor(0, 51, 102);

        public Form1()
        {
            InitializeComponent();
            InitializeDataGridColumns(); // Add this line
            InitializeSampleData();
            SetupUI();
        }

        private void InitializeDataGridColumns()
        {
            // Clear existing columns if any
            dataGridViewDaily.Columns.Clear();
            dataGridViewMonthly.Columns.Clear();

            // For daily attendance grid
            dataGridViewDaily.Columns.Add("EmployeeName", "Employee");
            dataGridViewDaily.Columns.Add("Department", "Department");
            dataGridViewDaily.Columns.Add("CheckIn", "Check-In");
            dataGridViewDaily.Columns.Add("CheckOut", "Check-Out");
            dataGridViewDaily.Columns.Add("HoursWorked", "Hours Worked");

            // For monthly summary grid
            dataGridViewMonthly.Columns.Add("EmployeeName", "Employee");
            dataGridViewMonthly.Columns.Add("Department", "Department");
            dataGridViewMonthly.Columns.Add("DaysPresent", "Days Present");
            dataGridViewMonthly.Columns.Add("TotalHours", "Total Hours");

            // Set column widths for better display
            if (dataGridViewDaily.Columns.Count >= 5)
            {
                dataGridViewDaily.Columns[0].Width = 150;
                dataGridViewDaily.Columns[1].Width = 150;
                dataGridViewDaily.Columns[2].Width = 100;
                dataGridViewDaily.Columns[3].Width = 100;
                dataGridViewDaily.Columns[4].Width = 120;
            }

            if (dataGridViewMonthly.Columns.Count >= 4)
            {
                dataGridViewMonthly.Columns[0].Width = 150;
                dataGridViewMonthly.Columns[1].Width = 150;
                dataGridViewMonthly.Columns[2].Width = 100;
                dataGridViewMonthly.Columns[3].Width = 120;
            }
        }

        private void InitializeSampleData()
        {
            // Add sample employees
            employees.Add(new Employee("EMP001", "John Smith", "Sales Department"));
            employees.Add(new Employee("EMP002", "Sarah Johnson", "Marketing Department"));
            employees.Add(new Employee("EMP003", "Michael Brown", "IT Department"));
            employees.Add(new Employee("EMP004", "Emily Davis", "HR Department"));
            employees.Add(new Employee("EMP005", "Robert Wilson", "Finance Department"));

            // Populate employee combo box
            cmbEmployees.Items.Clear();
            foreach (var emp in employees)
            {
                cmbEmployees.Items.Add($"{emp.Name} - {emp.Department}");
            }
            if (cmbEmployees.Items.Count > 0)
                cmbEmployees.SelectedIndex = 0;
        }

        private void SetupUI()
        {
            // Update date labels
            lblDate.Text = DateTime.Now.ToString("dddd, MMMM dd, yyyy");
            lblTime.Text = DateTime.Now.ToString("HH:mm:ss");

            // Start timer for clock
            var timer = new System.Windows.Forms.Timer
            {
                Interval = 1000
            };
            timer.Tick += (s, e) => lblTime.Text = DateTime.Now.ToString("HH:mm:ss");
            timer.Start();

            // Load today's attendance
            LoadTodaysAttendance();
            LoadMonthlySummary();
        }

        private void cmbEmployees_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbEmployees.SelectedIndex >= 0)
            {
                selectedEmployee = employees[cmbEmployees.SelectedIndex];
                UpdateButtonStates();
            }
        }

        private void UpdateButtonStates()
        {
            if (selectedEmployee == null) return;

            bool isCheckedIn = activeCheckIns.ContainsKey(selectedEmployee.Id);
            btnCheckIn.Enabled = !isCheckedIn;
            btnCheckOut.Enabled = isCheckedIn;
            btnCheckIn.BackColor = !isCheckedIn ? Color.FromArgb(76, 175, 80) : Color.LightGray;
            btnCheckOut.BackColor = isCheckedIn ? Color.FromArgb(244, 67, 54) : Color.LightGray;
        }

        private void btnCheckIn_Click(object sender, EventArgs e)
        {
            if (selectedEmployee == null)
            {
                MessageBox.Show("Please select an employee first.", "Warning",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DateTime checkInTime = DateTime.Now;
            activeCheckIns[selectedEmployee.Id] = checkInTime;

            // Add to daily grid
            dataGridViewDaily.Rows.Add(
                selectedEmployee.Name,
                selectedEmployee.Department,
                checkInTime.ToString("HH:mm:ss"),
                "-",
                "-"
            );

            UpdateButtonStates();
            MessageBox.Show($"Check-in recorded for {selectedEmployee.Name} at {checkInTime:HH:mm:ss}",
                "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnCheckOut_Click(object sender, EventArgs e)
        {
            if (selectedEmployee == null || !activeCheckIns.ContainsKey(selectedEmployee.Id))
            {
                MessageBox.Show("No active check-in found.", "Warning",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DateTime checkInTime = activeCheckIns[selectedEmployee.Id];
            DateTime checkOutTime = DateTime.Now;
            TimeSpan hoursWorked = checkOutTime - checkInTime;

            // Create attendance record
            var record = new AttendanceRecord(
                selectedEmployee.Id,
                DateTime.Now.Date,
                checkInTime,
                checkOutTime,
                hoursWorked.TotalHours
            );

            attendanceRecords.Add(record);

            // Update the grid row
            foreach (DataGridViewRow row in dataGridViewDaily.Rows)
            {
                if (row.Cells[0].Value?.ToString() == selectedEmployee.Name)
                {
                    row.Cells[3].Value = checkOutTime.ToString("HH:mm:ss");
                    row.Cells[4].Value = $"{hoursWorked.TotalHours:F2} hours";
                    break;
                }
            }

            activeCheckIns.Remove(selectedEmployee.Id);
            UpdateButtonStates();
            LoadMonthlySummary();

            MessageBox.Show($"Check-out recorded for {selectedEmployee.Name}. Hours worked: {hoursWorked.TotalHours:F2}",
                "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void LoadTodaysAttendance()
        {
            dataGridViewDaily.Rows.Clear();
            var today = DateTime.Now.Date;

            // Find today's records
            var todaysRecords = attendanceRecords
                .Where(r => r.Date.Date == today)
                .ToList();

            foreach (var record in todaysRecords)
            {
                var employee = employees.FirstOrDefault(e => e.Id == record.EmployeeId);
                if (employee != null)
                {
                    dataGridViewDaily.Rows.Add(
                        employee.Name,
                        employee.Department,
                        record.CheckIn.ToString("HH:mm:ss"),
                        record.CheckOut.ToString("HH:mm:ss"),
                        $"{record.HoursWorked:F2} hours"
                    );
                }
            }
        }

        private void LoadMonthlySummary()
        {
            dataGridViewMonthly.Rows.Clear();
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            // Group by employee for current month
            var monthlySummary = attendanceRecords
                .Where(r => r.Date.Month == currentMonth && r.Date.Year == currentYear)
                .GroupBy(r => r.EmployeeId)
                .Select(g => new
                {
                    EmployeeId = g.Key,
                    TotalHours = g.Sum(r => r.HoursWorked),
                    DaysPresent = g.Count()
                })
                .ToList();

            foreach (var summary in monthlySummary)
            {
                var employee = employees.FirstOrDefault(e => e.Id == summary.EmployeeId);
                if (employee != null)
                {
                    dataGridViewMonthly.Rows.Add(
                        employee.Name,
                        employee.Department,
                        summary.DaysPresent,
                        $"{summary.TotalHours:F2}"
                    );
                }
            }

            // Update summary labels
            lblTotalEmployees.Text = employees.Count.ToString();
            lblPresentToday.Text = dataGridViewDaily.Rows.Count.ToString();

            if (monthlySummary.Count > 0)
            {
                lblAvgHours.Text = $"{monthlySummary.Average(s => s.TotalHours):F2}";
                lblTotalHours.Text = $"{monthlySummary.Sum(s => s.TotalHours):F2}";
            }
            else
            {
                lblAvgHours.Text = "0";
                lblTotalHours.Text = "0";
            }
        }

        private void btnDownloadPDF_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "PDF Files (*.pdf)|*.pdf";
            saveFileDialog.FileName = $"Attendance_Report_{DateTime.Now:yyyyMMdd}.pdf";

            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                GeneratePDFReport(saveFileDialog.FileName);
                MessageBox.Show($"PDF report generated successfully!\nSaved to: {saveFileDialog.FileName}",
                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void GeneratePDFReport(string filePath)
        {
            using (FileStream fs = new FileStream(filePath, FileMode.Create))
            {
                Document document = new Document(PageSize.A4, 50, 50, 50, 50);
                PdfWriter writer = PdfWriter.GetInstance(document, fs);

                document.Open();

                // Add title
                iTextSharp.text.Font titleFont = iTextSharp.text.FontFactory.GetFont("Arial", 18, iTextSharp.text.Font.BOLD, DARK_BLUE);
                Paragraph title = new Paragraph("EMPLOYEE ATTENDANCE REPORT", titleFont);
                title.Alignment = Element.ALIGN_CENTER;
                title.SpacingAfter = 20f;
                document.Add(title);

                // Add company info
                iTextSharp.text.Font companyFont = iTextSharp.text.FontFactory.GetFont("Arial", 10, iTextSharp.text.Font.NORMAL, iTextSharp.text.BaseColor.DARK_GRAY);
                Paragraph company = new Paragraph("Corporate Solutions Inc.\n123 Business Street, Suite 100\nNew York, NY 10001\n\n", companyFont);
                company.Alignment = Element.ALIGN_CENTER;
                company.SpacingAfter = 20f;
                document.Add(company);

                // Add report date
                iTextSharp.text.Font dateFont = iTextSharp.text.FontFactory.GetFont("Arial", 10, iTextSharp.text.Font.BOLD, iTextSharp.text.BaseColor.BLACK);
                Paragraph reportDate = new Paragraph($"Report Date: {DateTime.Now.ToString("MMMM dd, yyyy HH:mm:ss")}", dateFont);
                reportDate.SpacingAfter = 20f;
                document.Add(reportDate);

                // Add summary section
                iTextSharp.text.Font sectionFont = iTextSharp.text.FontFactory.GetFont("Arial", 12, iTextSharp.text.Font.BOLD, DARK_BLUE);
                Paragraph summaryTitle = new Paragraph("Monthly Attendance Summary", sectionFont);
                summaryTitle.SpacingAfter = 10f;
                document.Add(summaryTitle);

                // Create summary table
                PdfPTable summaryTable = new PdfPTable(4);
                summaryTable.WidthPercentage = 100;
                summaryTable.SetWidths(new float[] { 2f, 2f, 1f, 1f });

                // Add table headers
                summaryTable.AddCell(CreateTableCell("Employee Name", true));
                summaryTable.AddCell(CreateTableCell("Department", true));
                summaryTable.AddCell(CreateTableCell("Days", true));
                summaryTable.AddCell(CreateTableCell("Total Hours", true));

                // Add data rows
                foreach (DataGridViewRow row in dataGridViewMonthly.Rows)
                {
                    if (row.Cells[0].Value != null)
                    {
                        summaryTable.AddCell(CreateTableCell(row.Cells[0].Value.ToString(), false));
                        summaryTable.AddCell(CreateTableCell(row.Cells[1].Value.ToString(), false));
                        summaryTable.AddCell(CreateTableCell(row.Cells[2].Value.ToString(), false));
                        summaryTable.AddCell(CreateTableCell(row.Cells[3].Value.ToString(), false));
                    }
                }

                document.Add(summaryTable);
                document.Add(new Paragraph("\n"));

                // Add detailed attendance section
                Paragraph detailTitle = new Paragraph("Daily Attendance Details", sectionFont);
                detailTitle.SpacingAfter = 10f;
                document.Add(detailTitle);

                // Create details table
                PdfPTable detailTable = new PdfPTable(5);
                detailTable.WidthPercentage = 100;
                detailTable.SetWidths(new float[] { 2f, 2f, 1.5f, 1.5f, 1.5f });

                // Add table headers
                detailTable.AddCell(CreateTableCell("Employee", true));
                detailTable.AddCell(CreateTableCell("Department", true));
                detailTable.AddCell(CreateTableCell("Check-In", true));
                detailTable.AddCell(CreateTableCell("Check-Out", true));
                detailTable.AddCell(CreateTableCell("Hours Worked", true));

                // Add data rows
                foreach (DataGridViewRow row in dataGridViewDaily.Rows)
                {
                    if (row.Cells[0].Value != null)
                    {
                        detailTable.AddCell(CreateTableCell(row.Cells[0].Value.ToString(), false));
                        detailTable.AddCell(CreateTableCell(row.Cells[1].Value.ToString(), false));
                        detailTable.AddCell(CreateTableCell(row.Cells[2].Value.ToString(), false));
                        detailTable.AddCell(CreateTableCell(row.Cells[3].Value.ToString(), false));
                        detailTable.AddCell(CreateTableCell(row.Cells[4].Value.ToString(), false));
                    }
                }

                document.Add(detailTable);
                document.Add(new Paragraph("\n\n"));

                // Add signature section
                iTextSharp.text.Font signatureFont = iTextSharp.text.FontFactory.GetFont("Arial", 10, iTextSharp.text.Font.NORMAL, iTextSharp.text.BaseColor.BLACK);
                Paragraph signature = new Paragraph();
                signature.Add(new Chunk("_________________________________\n", signatureFont));
                signature.Add(new Chunk("Authorized Signature\n", signatureFont));
                signature.Add(new Chunk("HR Manager\n", signatureFont));
                signature.Add(new Chunk("Corporate Solutions Inc.", signatureFont));
                signature.SpacingBefore = 50f;
                document.Add(signature);

                // Add footer
                iTextSharp.text.Font footerFont = iTextSharp.text.FontFactory.GetFont("Arial", 8, iTextSharp.text.Font.ITALIC, iTextSharp.text.BaseColor.GRAY);
                Paragraph footer = new Paragraph("\n\nThis is a computer-generated report. No signature required.", footerFont);
                footer.Alignment = Element.ALIGN_CENTER;
                document.Add(footer);

                document.Close();
                writer.Close();
            }
        }

        private PdfPCell CreateTableCell(string text, bool isHeader)
        {
            var cell = new iTextSharp.text.pdf.PdfPCell(new iTextSharp.text.Phrase(text,
                iTextSharp.text.FontFactory.GetFont("Arial", isHeader ? 10 : 9,
                isHeader ? iTextSharp.text.Font.BOLD : iTextSharp.text.Font.NORMAL,
                isHeader ? DARK_BLUE : iTextSharp.text.BaseColor.BLACK)));

            cell.BackgroundColor = isHeader ? DARK_BLUE : iTextSharp.text.BaseColor.WHITE;
            cell.Padding = 5;
            cell.HorizontalAlignment = iTextSharp.text.Element.ALIGN_LEFT;
            cell.VerticalAlignment = iTextSharp.text.Element.ALIGN_MIDDLE;
            cell.BorderWidth = 1;
            cell.BorderColor = iTextSharp.text.BaseColor.LIGHT_GRAY;

            return cell;
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            LoadTodaysAttendance();
            LoadMonthlySummary();
        }
    }

    // Employee class
    public class Employee
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Department { get; set; }

        public Employee(string id, string name, string department)
        {
            Id = id;
            Name = name;
            Department = department;
        }
    }

    // Attendance Record class
    public class AttendanceRecord
    {
        public string EmployeeId { get; set; }
        public DateTime Date { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public double HoursWorked { get; set; }

        public AttendanceRecord(string employeeId, DateTime date, DateTime checkIn, DateTime checkOut, double hoursWorked)
        {
            EmployeeId = employeeId;
            Date = date;
            CheckIn = checkIn;
            CheckOut = checkOut;
            HoursWorked = hoursWorked;
        }
    }
}