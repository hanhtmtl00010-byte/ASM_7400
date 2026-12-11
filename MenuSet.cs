using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ASM_7400
{
    internal class MenuSet
    {
        public static string Username { get; set; } = "";
        public static string Role { get; set; } = "";
        public static string FullName { get; set; } = "";
        public static int EmployeeId { get; set; } = 0;
        public static void SetSession(string username, string role, int employeeId, string fullName = "")
        {
            Username = (username ?? "").Trim();
            Role = string.IsNullOrWhiteSpace(role) ? "Staff" : role.Trim();
            EmployeeId = employeeId;
            FullName = (fullName ?? "").Trim();
        }

        public static bool IsManager()
        {
            string r = (Role ?? "").Trim().ToUpperInvariant();
            return r == "MANAGER" || r == "ADMIN" || r == "QUẢN LÍ" || r == "QUẢN LÝ";
        }

        public static bool IsStaff()
        {
            return !IsManager();
        }

        /// <summary>
        /// Gắn click tự động cho toàn bộ nút / menu item theo Name, Tag hoặc Text
        /// </summary>
        public static void BindMenuNavigation(Form currentForm, Control rootContainer)
        {
            if (currentForm == null || rootContainer == null) return;
            BindControlsRecursive(currentForm, rootContainer);
        }

        private static void BindControlsRecursive(Form currentForm, Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is Button || c is Label || c is Panel || c is PictureBox)
                {
                    string key = GetMenuKey(c);
                    if (!string.IsNullOrEmpty(key))
                    {
                        c.Click -= MenuControl_Click;
                        c.Click += MenuControl_Click;
                    }
                }

                if (c is ToolStrip ts)
                {
                    BindToolStripItems(currentForm, ts.Items);
                }

                if (c.HasChildren)
                {
                    BindControlsRecursive(currentForm, c);
                }
            }
        }

        private static void BindToolStripItems(Form currentForm, ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
            {
                string key = GetMenuKey(item.Name, item.Tag?.ToString(), item.Text);
                if (!string.IsNullOrEmpty(key))
                {
                    item.Click -= MenuItem_Click;
                    item.Click += MenuItem_Click;
                }

                if (item is ToolStripDropDownItem dropDown && dropDown.HasDropDownItems)
                {
                    BindToolStripItems(currentForm, dropDown.DropDownItems);
                }
            }
        }

        // Nếu mục menu là Panel có Label hoặc PictureBox bên trong mà control con không có Text/Tag riêng,
        // thì tự dò lên control cha gần nhất có key để không bị trượt click.
        private static string GetMenuKey(Control ctrl)
        {
            Control cur = ctrl;
            while (cur != null)
            {
                string key = GetMenuKey(cur.Name, cur.Tag?.ToString(), cur.Text);
                if (!string.IsNullOrEmpty(key))
                    return key;
                cur = cur.Parent;
            }
            return "";
        }

        private static string GetMenuKey(string name, string tag, string text)
        {
            string raw = $"{name} {tag} {text}".ToUpperInvariant();

            if (raw.Contains("LOGOUT") || raw.Contains("ĐĂNG XUẤT"))
                return "LOGOUT";
            if (raw.Contains("ACCOUNT") || raw.Contains("TÀI KHOẢN"))
                return "ACCOUNT";
            if (raw.Contains("CATEGORY") || raw.Contains("DANH MỤC"))
                return "CATEGORY";
            if (raw.Contains("EMPLOYEE") || raw.Contains("STAFF") || raw.Contains("NHÂN VIÊN"))
                return "EMPLOYEE";
            if (raw.Contains("SUPPLIER") || raw.Contains("NHÀ CUNG CẤP"))
                return "SUPPLIER";
            if (raw.Contains("CUSTOMER") || raw.Contains("KHÁCH HÀNG"))
                return "CUSTOMER";
            if (raw.Contains("PRODUCT") || raw.Contains("SẢN PHẨM") || raw.Contains("TOY"))
                return "PRODUCT";
            if (raw.Contains("ORDER") || raw.Contains("ĐƠN HÀNG") || raw.Contains("HÓA ĐƠN"))
                return "ORDER";
            if (raw.Contains("HOME") || raw.Contains("TRANG CHỦ") || raw.Contains("POS"))
                return "HOME";

            return "";
        }
        private static void MenuControl_Click(object sender, EventArgs e)
        {
            if (!(sender is Control c)) return;
            Form currentForm = c.FindForm();
            string key = GetMenuKey(c);
            if (!string.IsNullOrEmpty(key))
            {
                NavigateTo(currentForm, key);
            }
        }

        private static void MenuItem_Click(object sender, EventArgs e)
        {
            if (!(sender is ToolStripItem item)) return;
            Form currentForm = item.GetCurrentParent()?.FindForm();
            string key = GetMenuKey(item.Name, item.Tag?.ToString(), item.Text);
            if (!string.IsNullOrEmpty(key))
            {
                NavigateTo(currentForm, key);
            }
        }

        public static void NavigateTo(Form currentForm, string menuKey)
        {
            if (currentForm == null) return;

            switch (menuKey)
            {
                case "HOME":
                    OpenForm(currentForm, new Form1());
                    break;

                case "PRODUCT":
                    OpenForm(currentForm, new Product());
                    break;

                case "CUSTOMER":
                    OpenForm(currentForm, new Customer());
                    break;

                case "EMPLOYEE":
                    if (!IsManager())
                    {
                        MessageBox.Show("Chỉ quản lý mới có quyền truy cập mục Nhân viên!", "Phân quyền", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    OpenForm(currentForm, new Employee());
                    break;

                case "SUPPLIER":
                    if (!IsManager())
                    {
                        MessageBox.Show("Chỉ quản lý mới có quyền truy cập mục Nhà cung cấp!", "Phân quyền", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    OpenForm(currentForm, new Supplier());
                    break;

                case "ACCOUNT":
                    if (!IsManager())
                    {
                        MessageBox.Show("Chỉ quản lý mới có quyền truy cập mục QUẢN LÍ TÀI KHOẢN!", "Phân quyền", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    OpenForm(currentForm, new Accout());
                    break;
                case "CATEGORY":
                    if (!IsManager())
                    {
                        MessageBox.Show("Chỉ quản lý mới có quyền truy cập mục DANH MỤC!", "Phân quyền", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    OpenForm(currentForm, new Category());
                    break;

                case "ORDER":
                    // Nếu muốn Staff cũng mở được Order thì giữ nguyên như dưới;
                    // nếu chỉ cho Manager mở thì bỏ comment khối if bên dưới.
                    /*
                    if (!IsManager())
                    {
                        MessageBox.Show("Chỉ quản lý mới có quyền truy cập mục Đơn hàng!", "Phân quyền", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    */
                    OpenForm(currentForm, new Order());
                    break;

                case "LOGOUT":
                    Logout(currentForm);
                    break;
            }
        }

        public static void LoadUserSession(string connString, string username, int fallbackEmployeeId = 0)
        {
            Username = (username ?? "").Trim();
            EmployeeId = fallbackEmployeeId;
            Role = "Staff";

            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(connString))
                return;

            string[] queries =
            {
                "SELECT TOP 1 a.ROLE, a.EMPLOYEEID, e.FULLNAME FROM dbo.ACCOUNTS a LEFT JOIN dbo.EMPLOYEES e ON a.EMPLOYEEID = e.EMPLOYEEID WHERE a.USERNAME = @User;",
                "SELECT TOP 1 ROLE, EMPLOYEEID FROM dbo.ACCOUNTS WHERE USERNAME = @User;",
                "SELECT TOP 1 ROLE, EMPLOYEEID FROM dbo.ACCOUNT WHERE USERNAME = @User;"
            };

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                foreach (string sql in queries)
                {
                    try
                    {
                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.Add("@User", SqlDbType.NVarChar, 100).Value = Username;
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    if (reader.FieldCount > 0 && reader[0] != DBNull.Value)
                                    {
                                        string dbRole = reader[0].ToString().Trim();
                                        if (!string.IsNullOrWhiteSpace(dbRole))
                                            Role = dbRole;
                                    }

                                    if (reader.FieldCount > 1 && reader[1] != DBNull.Value &&
                                        int.TryParse(reader[1].ToString(), out int empId) && empId > 0)
                                    {
                                        EmployeeId = empId;
                                    }

                                    if (reader.FieldCount > 2 && reader[2] != DBNull.Value)
                                    {
                                        FullName = reader[2].ToString().Trim();
                                    }
                                    return;
                                }
                            }
                        }
                    }
                    catch
                    {
                        // Thử câu truy vấn tiếp theo nếu tên bảng/cột khác
                    }
                }
            }
        }

        public static void ApplyMenuPermissions(
            Control rootContainer,
            Label lblRoleInfo = null,
            IEnumerable<Control> managerOnlyControls = null,
            IEnumerable<ToolStripItem> managerOnlyMenuItems = null)
        {
            string displayRole = string.IsNullOrWhiteSpace(Role) ? "Staff" : Role.Trim();
            string displayName = !string.IsNullOrWhiteSpace(FullName) ? FullName : Username;

            if (lblRoleInfo != null)
            {
                lblRoleInfo.Text = string.IsNullOrWhiteSpace(displayName)
                    ? $"Role: {displayRole}"
                    : $"{displayName} ({displayRole})";
            }

            // Luôn bật hiển thị đầy đủ trên thanh menu, không làm khuyết khoảng trống
            if (managerOnlyControls != null)
            {
                foreach (Control ctrl in managerOnlyControls)
                {
                    if (ctrl == null) continue;
                    SetControlVisibleRecursive(ctrl, true, true);
                }
            }

            if (managerOnlyMenuItems != null)
            {
                foreach (ToolStripItem item in managerOnlyMenuItems)
                {
                    if (item == null) continue;
                    item.Enabled = true;
                    item.Visible = true;
                }
            }

            if (rootContainer != null)
            {
                ApplyPermissionsRecursive(rootContainer);
            }
        }
        public static void ClearSession()
        {
            Username = "";
            Role = "";
            FullName = "";
            EmployeeId = 0;
        }
        private static void ApplyPermissionsRecursive(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                string key = GetMenuKey(c.Name, c.Tag?.ToString(), c.Text);
                if (!string.IsNullOrEmpty(key))
                {
                    SetControlVisibleRecursive(c, true, true);
                }

                if (c is ToolStrip ts)
                {
                    ApplyToolStripItems(ts.Items);
                }

                if (c.HasChildren)
                {
                    ApplyPermissionsRecursive(c);
                }
            }
        }

        private static void SetControlVisibleRecursive(Control ctrl, bool visible, bool enabled)
        {
            ctrl.Visible = visible;
            ctrl.Enabled = enabled;
            foreach (Control child in ctrl.Controls)
            {
                SetControlVisibleRecursive(child, visible, enabled);
            }
        }

        private static void ApplyToolStripItems(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
            {
                item.Enabled = true;
                item.Visible = true;

                if (item is ToolStripDropDownItem dropDown && dropDown.HasDropDownItems)
                {
                    ApplyToolStripItems(dropDown.DropDownItems);
                }
            }
        }

        /// <summary>
        /// Mở form mới và ẩn/đóng form hiện tại để chuyển màn hình mượt
        /// </summary>
        public static void OpenForm(Form currentForm, Form nextForm, bool closeCurrent = false)
        {
            if (nextForm == null) return;

            nextForm.StartPosition = FormStartPosition.CenterScreen;
            nextForm.FormClosed += (s, e) =>
            {
                if (Application.OpenForms.Count == 0)
                {
                    Application.Exit();
                }
            };

            nextForm.Show();

            if (currentForm != null)
            {
                if (closeCurrent)
                {
                    currentForm.Close();
                }
                else
                {
                    currentForm.Hide();
                }
            }
        }

        /// <summary>
        /// Đăng xuất: xóa session và quay lại form Login
        /// </summary>
        public static void Logout(Form currentForm)
        {
            ClearSession();
            Form1.LoggedInEmployeeId = 0;
            Form1.LoggedInUsername = "";

            Login loginForm = new Login();
            loginForm.StartPosition = FormStartPosition.CenterScreen;
            loginForm.Show();

            if (currentForm != null)
            {
                currentForm.Close();
            }
        }
        public static void ApplyFormActionPermissions(Form form)
        {
            if (form == null || IsManager()) return; // Manager thì mở full quyền

            string formName = form.GetType().Name.ToUpperInvariant();

            switch (formName)
            {
                case "PRODUCT":
                case "CATEGORY":
                    // Cấm toàn bộ Add, Update, Delete
                    SetButtonsEnabled(form, false, "ADD", "THÊM", "UPDATE", "SỬA", "EDIT", "DELETE", "XÓA");
                    break;

                case "CUSTOMER":
                    // Cho Add và Update, chỉ cấm Delete
                    SetButtonsEnabled(form, false, "DELETE", "XÓA");
                    break;

                case "ORDER":
                case "ORDERS":
                    // Chỉ cho xem/tìm kiếm, cấm Update và Delete
                    SetButtonsEnabled(form, false, "UPDATE", "SỬA", "EDIT", "DELETE", "XÓA");
                    break;
            }
        }

        private static void SetButtonsEnabled(Control parent, bool enabled, params string[] keywords)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is Button btn)
                {
                    string raw = $"{btn.Name} {btn.Text}".ToUpperInvariant();
                    foreach (string kw in keywords)
                    {
                        if (raw.Contains(kw))
                        {
                            btn.Enabled = enabled;
                            break;
                        }
                    }
                }

                if (c.HasChildren)
                {
                    SetButtonsEnabled(c, enabled, keywords);
                }
            }
        }
    }
}

