using Microsoft.UI.Xaml.Media.Media3D;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class Matrix3DTests
{
	[Fact]
	public void Identity_multiplies_neutrally()
	{
		var scale = new Matrix3D(2, 0, 0, 0, 0, 3, 0, 0, 0, 0, 1, 0, 5, 6, 0, 1);
		Assert.True(Matrix3D.Identity.IsIdentity);
		Assert.False(scale.IsIdentity);
		Assert.Equal(scale, scale * Matrix3D.Identity);
		Assert.Equal(scale, Matrix3D.Identity * scale);
	}

	[Fact]
	public void Multiplication_applies_the_left_matrix_first_for_row_vectors()
	{
		var scale = new Matrix3D(2, 0, 0, 0, 0, 2, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);
		var move = new Matrix3D(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 10, 0, 0, 1);
		var scaleThenMove = scale * move;
		Assert.Equal(2, scaleThenMove.M11);
		Assert.Equal(10, scaleThenMove.OffsetX);
		var moveThenScale = move * scale;
		Assert.Equal(20, moveThenScale.OffsetX);
	}

	[Fact]
	public void An_invertible_matrix_inverts_to_the_identity_and_a_singular_one_does_not()
	{
		var m = new Matrix3D(2, 0, 0, 0, 0, 4, 0, 0, 0, 0, 1, 0, 3, 5, 0, 1);
		Assert.True(m.HasInverse);
		var inverse = m;
		inverse.Invert();
		var product = m * inverse;
		Assert.Equal(1, product.M11, 9);
		Assert.Equal(1, product.M22, 9);
		Assert.Equal(0, product.OffsetX, 9);
		Assert.Equal(0, product.OffsetY, 9);

		var singular = new Matrix3D(0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);
		Assert.False(singular.HasInverse);
		Assert.Throws<System.InvalidOperationException>(() =>
		{
			var copy = singular;
			copy.Invert();
		});
	}

	[Fact]
	public void Equality_hash_and_text_follow_the_sixteen_elements()
	{
		var a = new Matrix3D(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16);
		var b = new Matrix3D(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16);
		Assert.True(a == b);
		Assert.Equal(a.GetHashCode(), b.GetHashCode());
		Assert.False(a != b);
		Assert.Contains("16", a.ToString());
	}
}
