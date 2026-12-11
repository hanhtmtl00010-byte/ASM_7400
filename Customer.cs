using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Configuration;
namespace ASM_7400
{
    public partial class Customer : Form
    {
        private void LoadCustomerData()
        {
            try
            {
               
                CustomerDTV.AutoGenerateColumns = true;
                CustomerDTV.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                CustomerDTV.DataSource = DatabaseHelper.ExecuteQuery("SELECT * FROM CUSTOMERS");
                

            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải dữ liệu: " + ex.Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        public Customer()
        {
            InitializeComponent();
            lblDate.Text = DateTime.Now.ToString("ddd,dd/MM/yyyy");
            LoadCustomerData();
            CustomerDTV.AllowUserToAddRows = false;
            MenuSet.ApplyMenuPermissions(this, lblRoleInfo: null);
            MenuSet.ApplyFormActionPermissions(this);
            MenuSet.BindMenuNavigation(this, this);
            MenuSet.ApplyMenuPermissions(
            this,
            lblRoleInfo: lblRole,
            managerOnlyControls: new Control[] {  }
);
        }

        private void textBox4_TextChanged(object sender, EventArgs e)
        {

        }

        private void txtSearch_Enter(object sender, EventArgs e)
        {
            if (txtSearch.Text == "Search...")
            {
                txtSearch.Text = "";              
                txtSearch.ForeColor = Color.Black; 
            }
        }

        private void txtSearch_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                txtSearch.Text = "Search...";     
                txtSearch.ForeColor = Color.Gray; 
            }
        }

        private void Customer_Load(object sender, EventArgs e)
        {
           
            CustomerDTV.DefaultCellStyle.SelectionBackColor = Color.LightGray;

            
            CustomerDTV.DefaultCellStyle.SelectionForeColor = Color.Black;
        }
        private bool ValidateCustomerInput()
        {
            
            if (string.IsNullOrWhiteSpace(txtCustomerName.Text) ||
                string.IsNullOrWhiteSpace(txtPhone.Text) ||
                string.IsNullOrWhiteSpace(txtEmail.Text))
            {
                MessageBox.Show("Please fill in all required information!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

           
            string phone = txtPhone.Text.Trim();

            
            if (phone.Length < 10 || phone.Length > 11)
            {
                MessageBox.Show("Phone number must be between 10 and 11 digits long!", "Format Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPhone.Focus();
                return false;
            }

            
            if (!phone.StartsWith("0"))
            {
                MessageBox.Show("Phone number must start with the digit 0!", "Format Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPhone.Focus();
                return false;
            }

            
            foreach (char c in phone)
            {
                if (!char.IsDigit(c))
                {
                    MessageBox.Show("Phone number can only contain digits!", "Format Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPhone.Focus();
                    return false;
                }
            }

            
            string email = txtEmail.Text.Trim();

            
            if (!email.EndsWith("@gmail.com") || email.Length <= 10)
            {
                MessageBox.Show("Invalid email format! Please enter a valid @gmail.com address.", "Format Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtEmail.Focus();
                return false;
            }

            return true; 
        }
        private void button9_Click(object sender, EventArgs e)
        {
            try
            {
                if (!ValidateCustomerInput()) return;
               
                string query = "INSERT INTO CUSTOMERS (CUSTOMERNAME, PHONE, EMAIL, ADDRESS) " +
                               "VALUES (@Name, @Phone, @Email, @Address)";

              
                string connString = System.Configuration.ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                       
                        cmd.Parameters.AddWithValue("@Name", txtCustomerName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Phone", txtPhone.Text.Trim());
                        cmd.Parameters.AddWithValue("@Email", txtEmail.Text.Trim());
                        cmd.Parameters.AddWithValue("@Address", txtAddress.Text.Trim());

                     
                        cmd.ExecuteNonQuery();
                    }
                }

                
                MessageBox.Show("Customer added successfully!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadCustomerData();

               
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error occurred while adding data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        
        private void ClearTextBoxes()
        {
            txtCustomerID.Clear();
            txtCustomerName.Clear();
            txtPhone.Clear();
            txtEmail.Clear();
            txtAddress.Clear();
            txtCustomerName.Focus();
            txtSearch.Text = "Search...";
        }

        private void CustomerDTV_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = CustomerDTV.Rows[e.RowIndex];

               
                 txtCustomerID.Text = row.Cells["CUSTOMERID"].Value.ToString(); 

                txtCustomerName.Text = row.Cells["CUSTOMERNAME"].Value.ToString();
                txtPhone.Text = row.Cells["PHONE"].Value.ToString();
                txtEmail.Text = row.Cells["EMAIL"].Value.ToString();
                txtAddress.Text = row.Cells["ADDRESS"].Value.ToString();
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                
               
                if (CustomerDTV.CurrentRow == null || CustomerDTV.CurrentRow.IsNewRow ||
                    CustomerDTV.CurrentRow.Cells["CUSTOMERID"].Value == DBNull.Value)
                {
                    MessageBox.Show("Please select a customer to edit in the table!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtCustomerName.Text) || string.IsNullOrWhiteSpace(txtPhone.Text))
                {
                    MessageBox.Show("Please do not leave Name and Phone empty!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
                }
                if (!ValidateCustomerInput()) return;
               
                int customerID = Convert.ToInt32(CustomerDTV.CurrentRow.Cells["CUSTOMERID"].Value);

               
                string query = "UPDATE CUSTOMERS SET CUSTOMERNAME = @Name, PHONE = @Phone, EMAIL = @Email, ADDRESS = @Address " +
                               "WHERE CUSTOMERID = @ID";

               
                string connString = System.Configuration.ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                       
                        cmd.Parameters.AddWithValue("@ID", customerID);
                        cmd.Parameters.AddWithValue("@Name", txtCustomerName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Phone", txtPhone.Text.Trim());
                        cmd.Parameters.AddWithValue("@Email", txtEmail.Text.Trim());
                        cmd.Parameters.AddWithValue("@Address", txtAddress.Text.Trim());

                        
                        cmd.ExecuteNonQuery();
                    }
                }

                
                MessageBox.Show("Customer information updated successfully!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadCustomerData(); 
                ClearTextBoxes();   
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error occurred while updating: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            try
            {
               
               
                if (CustomerDTV.CurrentRow == null || CustomerDTV.CurrentRow.IsNewRow ||
                    CustomerDTV.CurrentRow.Cells["CUSTOMERID"].Value == DBNull.Value ||
                    string.IsNullOrWhiteSpace(CustomerDTV.CurrentRow.Cells["CUSTOMERID"].Value?.ToString()))
                {
                    MessageBox.Show("Please select the correct customer row to delete!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                
                DialogResult dialogResult = MessageBox.Show("Are you sure you want to delete this customer?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (dialogResult == DialogResult.No)
                {
                    return;
                }

                
                int customerID = Convert.ToInt32(CustomerDTV.CurrentRow.Cells["CUSTOMERID"].Value);

                
                string query = "DELETE FROM CUSTOMERS WHERE CUSTOMERID = @ID";

                string connString = System.Configuration.ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ID", customerID);
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Customer deleted successfully!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information); LoadCustomerData();
                ClearTextBoxes();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error occurred while deleting data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            ClearTextBoxes();

           
            if (CustomerDTV.CurrentCell != null)
            {
                CustomerDTV.ClearSelection();
            }

            
            txtSearch.Text = "Search...";
            txtSearch.ForeColor = System.Drawing.Color.Gray;

           
            LoadCustomerData();
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtSearch.Text) || txtSearch.Text == "Search...")
                {
                    LoadCustomerData(); 
                }

                
                string keyword = txtSearch.Text.Trim();
                string query = "SELECT * FROM CUSTOMERS WHERE CUSTOMERID LIKE @Keyword OR CUSTOMERNAME LIKE @Keyword OR PHONE LIKE @Keyword OR EMAIL LIKE @Keyword";

                string connString = System.Configuration.ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                       
                        cmd.Parameters.AddWithValue("@Keyword", "%" + keyword + "%");

                        
                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            System.Data.DataTable dt = new System.Data.DataTable();
                            da.Fill(dt);

                          
                            CustomerDTV.DataSource = dt;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error occurred while searching: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void txtSearch_MaskInputRejected(object sender, MaskInputRejectedEventArgs e)
        {
          

        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            btnSearch_Click(sender, e);
        }

        private void fileSystemWatcher1_Changed(object sender, System.IO.FileSystemEventArgs e)
        {

        }
    }
  
    }
