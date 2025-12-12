using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.Data.SqlTypes;

namespace VectorDataAI.Models;

public class CloudService
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    [Column(TypeName = "vector(384)")]
    public SqlVector<float> Vector { get; set; }
}