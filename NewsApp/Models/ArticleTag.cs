using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NewsApp.Models
{
    [Table("ArticleTags")]
    public class ArticleTag
    {
        public int ArticleId { get; set; }
        public NewsArticle Article { get; set; }
        public int TagId { get; set; }
        public Tag Tag { get; set; }
    }
}