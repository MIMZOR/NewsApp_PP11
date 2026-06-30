using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System;
using System.Collections.Generic;
using System.Linq;
using NewsApp.Models;
using Microsoft.EntityFrameworkCore;

namespace NewsApp
{
    public partial class NewsWindow : Window
    {
        private User currentUser;
        private AppDbContext db;
        private NewsArticle selectedArticle = null;
        private Category selectedCategory = null;
        private int? selectedTagId = null;

        public NewsWindow(User user)
        {
            InitializeComponent();
            currentUser = user;
            UserInfoText.Text = $" | {user.Role}: {user.Login}";
            db = new AppDbContext();

            ApplyRolePermissions();

            LoadCategories();
            LoadArticlesList();
            LoadCategoriesList();
            LoadTagsForFilter();
        }

        private void ApplyRolePermissions()
        {
            bool isReader = currentUser.Role == "Читатель";

            AddArticleButton.Visibility = isReader ? Visibility.Collapsed : Visibility.Visible;
            SaveArticleButton.Visibility = isReader ? Visibility.Collapsed : Visibility.Visible;
            DeleteArticleButton.Visibility = isReader ? Visibility.Collapsed : Visibility.Visible;

            Categories.Visibility = isReader ? Visibility.Collapsed : Visibility.Visible;

            TopicBox.IsReadOnly = isReader;
            ContentBox.IsReadOnly = isReader;
            DatePicker.IsEnabled = !isReader;
            CategoryCombo.IsEnabled = !isReader;
            TagsBox.IsReadOnly = isReader;

            CommentTextBox.IsEnabled = true;
        }
        private bool HasEditRights()
        {
            if (currentUser.Role == "Читатель")
            {
                MessageBox.Show("У вас нет прав на выполнение этого действия.", "Ограничение", MessageBoxButton.OK, MessageBoxImage.Information);
                return false;
            }
            return true;
        }
        private void LoadCategories()
        {
            var categories = db.Categories.ToList();
            CategoryCombo.ItemsSource = categories;
            CategoryCombo.DisplayMemberPath = "Name";
            CategoryCombo.SelectedValuePath = "Id";
            CategoryCombo.SelectedIndex = -1;
        }
        private void ClearArticleFields()
        {
            TopicBox.Text = "";
            ContentBox.Text = "";
            DatePicker.SelectedDate = null;
            CategoryCombo.SelectedIndex = -1;
            TagsBox.Text = "";
            CommentsList.ItemsSource = null;
            selectedArticle = null;
        }
        private void LoadTagsForFilter()
        {
            var tags = new List<Tag> { new Tag { Id = -1, Name = "Все" } };  // фиктивный тег для сброса
            tags.AddRange(db.Tags.OrderBy(t => t.Name));
            TagFilterCombo.ItemsSource = tags;
            TagFilterCombo.DisplayMemberPath = "Name";
            TagFilterCombo.SelectedValuePath = "Id";
            TagFilterCombo.SelectedIndex = 0;  // "Все"
            selectedTagId = null;
        }
        private void LoadArticlesList()
        {
            IQueryable<NewsArticle> query = db.NewsArticles
                .Include(a => a.Category)
                .Include(a => a.ArticleTags);

            if (selectedTagId.HasValue && selectedTagId != -1)
            {
                query = query.Where(a => a.ArticleTags.Any(at => at.TagId == selectedTagId.Value));
            }

            var articles = query.OrderByDescending(a => a.PublishDate).ToList();
            ArticlesListBox.ItemsSource = articles;
            ClearArticleFields();
        }
        private void TagFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TagFilterCombo.SelectedValue is int id && id != -1)
            {
                selectedTagId = id;
            }
            else
            {
                selectedTagId = null;
            }
            LoadArticlesList();
        }
        private void ResetFilterButton_Click(object sender, RoutedEventArgs e)
        {
            TagFilterCombo.SelectedIndex = 0;
        }
        private void ArticlesListBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (ArticlesListBox.SelectedItem is NewsArticle article)
            {
                selectedArticle = article;
                TopicBox.Text = article.Title;
                ContentBox.Text = article.Content ?? "";
                DatePicker.SelectedDate = article.PublishDate;
                CategoryCombo.SelectedValue = article.CategoryId;

                var tagIds = db.ArticleTags
                    .Where(at => at.ArticleId == article.Id)
                    .Select(at => at.TagId)
                    .ToList();
                var tagNames = db.Tags
                    .Where(t => tagIds.Contains(t.Id))
                    .Select(t => t.Name)
                    .ToList();
                TagsBox.Text = string.Join(", ", tagNames);

                LoadComments(article.Id);
            }
            else
            {
                ClearArticleFields();
            }
        }
        private void LoadComments(int articleId)
        {
            var comments = db.Comments
                .Where(c => c.ArticleId == articleId)
                .Include(c => c.User)
                .OrderBy(c => c.Date)
                .Select(c => $"{c.User.Login} ({c.Date:g}): {c.Text}")
                .ToList();
            CommentsList.ItemsSource = comments;
        }
        private void AddArticle_Click(object sender, RoutedEventArgs e)
        {
            if (!HasEditRights()) return;

            if (string.IsNullOrWhiteSpace(TopicBox.Text) || DatePicker.SelectedDate == null)
            {
                MessageBox.Show("Заполните тему и дату.");
                return;
            }

            var article = new NewsArticle
            {
                Title = TopicBox.Text.Trim(),
                Content = ContentBox.Text.Trim(),
                PublishDate = DatePicker.SelectedDate.Value,
                CategoryId = CategoryCombo.SelectedValue as int?
            };

            db.NewsArticles.Add(article);
            db.SaveChanges();
            UpdateArticleTags(article, TagsBox.Text);
            LoadArticlesList();
            LoadTagsForFilter();
            ArticlesListBox.SelectedItem = article;
            MessageBox.Show("Статья добавлена.");
        }
        private void SaveArticle_Click(object sender, RoutedEventArgs e)
        {
            if (!HasEditRights()) return;

            if (selectedArticle == null)
            {
                MessageBox.Show("Выберите статью для редактирования.");
                return;
            }
            if (string.IsNullOrWhiteSpace(TopicBox.Text) || DatePicker.SelectedDate == null)
            {
                MessageBox.Show("Заполните тему и дату.");
                return;
            }

            selectedArticle.Title = TopicBox.Text.Trim();
            selectedArticle.Content = ContentBox.Text.Trim();
            selectedArticle.PublishDate = DatePicker.SelectedDate.Value;
            selectedArticle.CategoryId = CategoryCombo.SelectedValue as int?;

            UpdateArticleTags(selectedArticle, TagsBox.Text);
            db.SaveChanges();
            LoadArticlesList();
            LoadTagsForFilter();
            ArticlesListBox.SelectedItem = selectedArticle;
            MessageBox.Show("Статья обновлена.");
        }
        private void DeleteArticle_Click(object sender, RoutedEventArgs e)
        {
            if (!HasEditRights()) return;

            if (selectedArticle == null)
            {
                MessageBox.Show("Выберите статью для удаления.");
                return;
            }
            if (MessageBox.Show("Удалить выбранную статью и все связанные комментарии?", "Подтверждение",
                MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                var comments = db.Comments.Where(c => c.ArticleId == selectedArticle.Id);
                db.Comments.RemoveRange(comments);
                db.NewsArticles.Remove(selectedArticle);
                db.SaveChanges();
                LoadArticlesList();
                ClearArticleFields();
                LoadTagsForFilter();
            }
        }
        private void AddComment_Click(object sender, RoutedEventArgs e)
        {
            if (selectedArticle == null)
            {
                MessageBox.Show("Выберите статью для комментария.");
                return;
            }
            string text = CommentTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                MessageBox.Show("Введите текст комментария.");
                return;
            }
            var comment = new Comment
            {
                Text = text,
                Date = DateTime.Now,
                ArticleId = selectedArticle.Id,
                UserId = currentUser.Id
            };
            db.Comments.Add(comment);
            db.SaveChanges();
            LoadComments(selectedArticle.Id);
            CommentTextBox.Text = "";
        }
        private void UpdateArticleTags(NewsArticle article, string tagsInput)
        {
            var existingTags = db.ArticleTags.Where(at => at.ArticleId == article.Id);
            db.ArticleTags.RemoveRange(existingTags);

            if (!string.IsNullOrWhiteSpace(tagsInput))
            {
                var tagNames = tagsInput.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                        .Select(t => t.Trim())
                                        .Distinct();
                foreach (var name in tagNames)
                {
                    if (string.IsNullOrEmpty(name)) continue;
                    var tag = db.Tags.FirstOrDefault(t => t.Name == name);
                    if (tag == null)
                    {
                        tag = new Tag { Name = name };
                        db.Tags.Add(tag);
                        db.SaveChanges();
                    }
                    db.ArticleTags.Add(new ArticleTag { ArticleId = article.Id, TagId = tag.Id });
                }
            }
            db.SaveChanges();
        }
        private void LoadCategoriesList()
        {
            var categories = db.Categories.ToList();
            CategoriesListBox.ItemsSource = categories;
            CategoryNameBox.Text = "";
            selectedCategory = null;
            CategoryStatus.Text = "";
        }
        private void CategoriesListBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (CategoriesListBox.SelectedItem is Category category)
            {
                selectedCategory = category;
                CategoryNameBox.Text = category.Name;
            }
            else
            {
                selectedCategory = null;
                CategoryNameBox.Text = "";
            }
        }
        private void AddCategory_Click(object sender, RoutedEventArgs e)
        {
            if (!HasEditRights()) return;

            string name = CategoryNameBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Введите название категории.");
                return;
            }
            if (db.Categories.Any(c => c.Name == name))
            {
                MessageBox.Show("Категория с таким названием уже существует.");
                return;
            }
            var category = new Category { Name = name };
            db.Categories.Add(category);
            db.SaveChanges();
            LoadCategoriesList();
            LoadCategories();
            CategoryStatus.Text = "Категория добавлена.";
        }
        private void SaveCategory_Click(object sender, RoutedEventArgs e)
        {
            if (!HasEditRights()) return;

            if (selectedCategory == null)
            {
                MessageBox.Show("Выберите категорию для редактирования.");
                return;
            }
            string name = CategoryNameBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Название не может быть пустым.");
                return;
            }
            if (db.Categories.Any(c => c.Name == name && c.Id != selectedCategory.Id))
            {
                MessageBox.Show("Категория с таким названием уже существует.");
                return;
            }
            selectedCategory.Name = name;
            db.SaveChanges();
            LoadCategoriesList();
            LoadCategories();
            CategoryStatus.Text = "Категория обновлена.";
        }
        private void DeleteCategory_Click(object sender, RoutedEventArgs e)
        {
            if (!HasEditRights()) return;

            if (selectedCategory == null)
            {
                MessageBox.Show("Выберите категорию для удаления.");
                return;
            }
            if (db.NewsArticles.Any(a => a.CategoryId == selectedCategory.Id))
            {
                if (MessageBox.Show("С этой категорией связаны статьи. При удалении категории поле категории у статей станет пустым. Продолжить?",
                    "Предупреждение", MessageBoxButton.YesNo) == MessageBoxResult.No)
                {
                    return;
                }
                var articles = db.NewsArticles.Where(a => a.CategoryId == selectedCategory.Id).ToList();
                foreach (var article in articles)
                {
                    article.CategoryId = null;
                }
            }
            db.Categories.Remove(selectedCategory);
            db.SaveChanges();
            LoadCategoriesList();
            LoadCategories();
            CategoryStatus.Text = "Категория удалена.";
        }
        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            db.Dispose();
            new MainWindow().Show();
            this.Close();
        }
    }
}