using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace ChudoObuv;

public partial class CatalogForm : Form
{
    const string Sql = @"
SELECT t.id AS КодТовара, t.[Наименование товара] AS Наименование, t.Описание, t.Состав, t.Изображение,
  c.Категория, m.Производство AS Производитель,
  (SELECT ISNULL(SUM([count]),0) FROM Stock_items WHERE id_tovar=t.id) AS Всего, t.Цена AS Старая,
  CAST(t.Цена*IIF(EXISTS(SELECT 1 FROM Order_stock os JOIN Stock_items s ON s.id=os.id_stock_items
    JOIN Orders_import o ON o.id=os.id_order WHERE s.id_tovar=t.id AND o.[Дата заказа]>=@from AND o.[Дата заказа]<@to),1,0.75) AS decimal(10,2)) AS Цена
FROM Products t JOIN Categories c ON c.id=t.id_category JOIN Manufactures m ON m.id=t.id_manufactures
WHERE (t.[Наименование товара] LIKE '%'+@text+'%' OR t.Описание LIKE '%'+@text+'%') AND (@cat='' OR c.Категория=@cat) ";

    public CatalogForm(bool pick)
    {
        InitializeComponent(); Ui.SetIcon(this);
        logo.Image = Ui.Logo(); userName.Text = User.Name;
        exit.Text = pick ? "Закрыть" : "Выйти"; exit.Click += (_, _) => Close();
        bool auth = User.Id != 0;
        search.Visible = category.Visible = sort.Visible = cart.Visible = auth;
        orders.Visible = auth && User.IsManager && !pick;
        if (auth)
        {
            category.Items.Add("Все категории");
            foreach (DataRow r in Db.Query("SELECT Категория FROM Categories ORDER BY Категория").Rows) category.Items.Add(r[0]);
            sort.Items.AddRange(new object[] { "Без сортировки", "Цена ↑", "Цена ↓" });
            category.SelectedIndex = sort.SelectedIndex = 0;
            search.TextChanged += (_, _) => Load();
            category.SelectedIndexChanged += (_, _) => Load();
            sort.SelectedIndexChanged += (_, _) => Load();
            cart.Click += (_, _) => { new CartForm().ShowDialog(); Load(); };
            orders.Click += (_, _) => { new OrdersForm().ShowDialog(); Load(); };
        }
        Load();
    }

    void Load()
    {
        var to = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        string ord = sort.SelectedIndex == 1 ? "ORDER BY Цена" : sort.SelectedIndex == 2 ? "ORDER BY Цена DESC" : "ORDER BY Наименование";
        string cat = category.SelectedIndex > 0 ? category.Text : "";
        list.Controls.Clear();
        try {
            foreach (DataRow r in Db.Query(Sql + ord, "@from", to.AddMonths(-1), "@to", to, "@text", search.Text.Trim(), "@cat", cat).Rows)
                list.Controls.Add(Card(r));
        } catch (Exception ex) { Ui.Error(ex.Message); }
    }

    Panel Card(DataRow r)
    {
        int n = Convert.ToInt32(r["Всего"]);
        var p = new Panel { Size = new Size(880, 120), BorderStyle = BorderStyle.FixedSingle, Cursor = Cursors.Hand, BackColor = n <= 3 ? Ui.Red : Color.White };
        p.Controls.Add(new PictureBox { Image = Ui.Photo(r["Изображение"] as string), SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(10, 10, 100, 100) });
        p.Controls.Add(new Label { Text = r["Производитель"] + " | " + r["Наименование"], Font = Ui.Bold, Location = new Point(130, 8), Size = new Size(540, 26) });
        p.Controls.Add(new Label { Text = ((decimal)r["Цена"]).ToString("N0") + " ₽", Font = new Font("Calibri", 14F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight, Location = new Point(690, 40), Size = new Size(180, 30) });
        p.Controls.Add(new Label { Text = "Категория: " + r["Категория"], Location = new Point(130, 40), Size = new Size(540, 22) });
        p.Controls.Add(new Label { Text = "Количество: " + (n > 5 ? "много" : "мало"), Location = new Point(130, 62), Size = new Size(540, 22) });
        p.Controls.Add(new Label { Text = "Состав: " + r["Состав"], Location = new Point(130, 86), Size = new Size(540, 22) });
        if ((decimal)r["Старая"] > (decimal)r["Цена"])
            p.Controls.Add(new Label { Text = ((decimal)r["Старая"]).ToString("N0") + " ₽", Font = new Font("Calibri", 10F, FontStyle.Strikeout), TextAlign = ContentAlignment.MiddleRight, Location = new Point(690, 14), Size = new Size(180, 22) });
        EventHandler open = (_, _) => new ProductForm(r).ShowDialog();
        p.Click += open; foreach (Control c in p.Controls) c.Click += open;
        return p;
    }
}
