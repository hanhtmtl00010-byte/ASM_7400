using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ASM_7400
{
    public partial class Order : Form
    {
        string connString = ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;
        string selectedOrderID = "";
        public Order()
        {
            InitializeComponent();
            LoadOrders();
            MenuSet.ApplyMenuPermissions(this, lblRoleInfo: lblRole, managerOnlyControls: new Control[] { });
            MenuSet.ApplyFormActionPermissions(this);
            MenuSet.BindMenuNavigation(this, this);
            OrdersDTV.AutoGenerateColumns = true;
            OrdersDTV.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            OrderDetailDTV.AutoGenerateColumns = true;
            OrderDetailDTV.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            OrdersDTV.DefaultCellStyle.SelectionBackColor = Color.LightGray;
            OrderDetailDTV.DefaultCellStyle.SelectionBackColor = Color.LightGray;
            OrdersDTV.DefaultCellStyle.SelectionForeColor = Color.Black;
            OrderDetailDTV.DefaultCellStyle.SelectionForeColor = Color.Black;

            OrdersDTV.AllowUserToAddRows = false;
            OrderDetailDTV.AllowUserToAddRows = false;

           
            lblDate.Text = DateTime.Now.ToString("ddd, dd/MM/yyyy");
            cboStatus.Items.Clear();
            cboStatus.Items.Add("ALL");
            cboStatus.Items.Add("Processing");
            cboStatus.Items.Add("Completed");
            cboStatus.Items.Add("Cancelled");
            cboStatus.SelectedIndex = 0; 

            LoadOrders();

        }

        private void Order_Load(object sender, EventArgs e)
        {
           
            if (cboStatus.Items.Count > 0)
            {
                cboStatus.SelectedIndex = 0;
            }

          
            LoadOrders();
            ClearOrderDetail();

        }
        private void LoadOrders()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string query = @"SELECT 
                                    o.ORDERID, 
                                    c.CUSTOMERNAME, 
                                    e.FULLNAME AS EMPLOYEENAME, 
                                    o.TOTAL, 
                                    o.STATUS
                                   FROM ORDERS o
                                   JOIN CUSTOMERS c ON o.CUSTOMERID = c.CUSTOMERID
                                   JOIN EMPLOYEES e ON o.EMPLOYEEID = e.EMPLOYEEID";

                  
                    if (cboStatus.SelectedItem != null && cboStatus.SelectedItem.ToString() != "ALL")
                    {
                        query += " WHERE o.STATUS = @Status";
                    }

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        if (cboStatus.SelectedItem != null && cboStatus.SelectedItem.ToString() != "ALL")
                        {
                            cmd.Parameters.AddWithValue("@Status", cboStatus.SelectedItem.ToString());
                        }

                        SqlDataAdapter da = new SqlDataAdapter(cmd);
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        OrdersDTV.DataSource = dt;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load order list: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void LoadOrderDetail(string orderID)
        {
            if (string.IsNullOrEmpty(orderID))
            {
                ClearOrderDetail();
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string query = @"SELECT 
                                    od.ORDERDETAILID, 
                                    od.ORDERID, 
                                    p.PRODUCTNAME, 
                                    od.QUANTITY, 
                                    p.PRICE AS UNITPRICE, 
                                    (od.QUANTITY * p.PRICE) AS SUBTOTAL
                                   FROM ORDER_DETAILS od
                                   JOIN PRODUCT p ON od.PRODUCTID = p.PRODUCTID
                                   WHERE od.ORDERID = @OrderID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@OrderID", orderID);
                        SqlDataAdapter da = new SqlDataAdapter(cmd);
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        OrderDetailDTV.DataSource = dt;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load order details: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ClearOrderDetail()
        {
            if (OrderDetailDTV.DataSource is DataTable dtDetail)
            {
                dtDetail.Clear();
            }
            else
            {
                OrderDetailDTV.DataSource = null;
            }
        }

        private void OrdersDTV_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = OrdersDTV.Rows[e.RowIndex];

                
                selectedOrderID = row.Cells["ORDERID"].Value.ToString();

                
                LoadOrderDetail(selectedOrderID);

               
                string total = row.Cells["TOTAL"].Value.ToString();
                lblToTal.Text = $"Total for Order {selectedOrderID}: {total}đ";

                
                string currentStatus = row.Cells["STATUS"].Value.ToString();
                if (cboStatus.Items.Contains(currentStatus))
                {
                    cboStatus.SelectedItem = currentStatus;
                }
            }
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            if (txtSearch.Text == "Search..." || string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                LoadOrders();
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string query = @"SELECT 
                                    o.ORDERID, 
                                    c.CUSTOMERNAME, 
                                    e.FULLNAME AS EMPLOYEENAME, 
                                    o.TOTAL, 
                                    o.STATUS
                                   FROM ORDERS o
                                   JOIN CUSTOMERS c ON o.CUSTOMERID = c.CUSTOMERID
                                   JOIN EMPLOYEES e ON o.EMPLOYEEID = e.EMPLOYEEID
                                   WHERE CAST(o.ORDERID AS VARCHAR) LIKE @SearchKey 
                              OR c.CUSTOMERNAME LIKE @SearchKey";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@SearchKey", "%" + txtSearch.Text.Trim() + "%");
                        SqlDataAdapter da = new SqlDataAdapter(cmd);
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        OrdersDTV.DataSource = dt;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error searching: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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

        private void btnreset_Click(object sender, EventArgs e)
        {
            txtSearch.Text = "Search...";
            txtSearch.ForeColor = Color.Gray;

            selectedOrderID = "";
            if (OrdersDTV.SelectedRows.Count > 0 || OrdersDTV.CurrentCell != null)
            {
                OrdersDTV.ClearSelection();
            }

            ClearOrderDetail();
            lblToTal.Text = "Total: $0";

            if (cboStatus.Items.Count > 0)
            {
                cboStatus.SelectedIndex = 0; 
            }

            LoadOrders(); 
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(selectedOrderID))
            {
                MessageBox.Show("Please select an order from the table to update its status!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (cboStatus.SelectedItem == null)
            {
                MessageBox.Show("Please select a new status in the ComboBox!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string newStatus = cboStatus.SelectedItem.ToString();

            if (newStatus == "ALL")
            {
                MessageBox.Show("Cannot update status to 'ALL'!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult dialogResult = MessageBox.Show($"Are you sure you want to change the status of order [{selectedOrderID}] to '{newStatus}'?", "Confirm Update"
                , MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (dialogResult == DialogResult.No) return;

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string query = "UPDATE ORDERS SET STATUS = @Status WHERE ORDERID = @OrderID";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Status", newStatus);
                        cmd.Parameters.AddWithValue("@OrderID", selectedOrderID);

                        conn.Open();
                        int rowsAffected = cmd.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            MessageBox.Show($"Successfully updated status for order {selectedOrderID}!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            LoadOrders();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating status: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(selectedOrderID))
            {
                MessageBox.Show("Please select an order from the table to delete!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult dialogResult = MessageBox.Show($"WARNING: Permanently delete order [{selectedOrderID}]?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (dialogResult == DialogResult.No) return;

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // Xóa bảng con trước
                            string deleteDetailsQuery = "DELETE FROM ORDER_DETAILS WHERE ORDERID = @OrderID";
                            using (SqlCommand cmdDetails = new SqlCommand(deleteDetailsQuery, conn, transaction))
                            {
                                cmdDetails.Parameters.AddWithValue("@OrderID", selectedOrderID);
                                cmdDetails.ExecuteNonQuery();
                            }

                            // Xóa bảng cha sau
                            string deleteOrderQuery = "DELETE FROM ORDERS WHERE ORDERID = @OrderID";
                            using (SqlCommand cmdOrder = new SqlCommand(deleteOrderQuery, conn, transaction))
                            {
                                cmdOrder.Parameters.AddWithValue("@OrderID", selectedOrderID);
                                cmdOrder.ExecuteNonQuery();
                            }

                            transaction.Commit();
                            MessageBox.Show($"Successfully deleted order {selectedOrderID}!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                            selectedOrderID = "";
                            ClearOrderDetail();
                            LoadOrders();
                        }
                        catch (Exception exTrans)
                        {
                            transaction.Rollback();
                            MessageBox.Show("Error in transaction: " + exTrans.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error connecting while deleting: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
           
        }
    }
}
