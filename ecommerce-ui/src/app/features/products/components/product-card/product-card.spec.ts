import { ComponentFixture, TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';

import { ProductCard } from './product-card';
import { Product } from '../../models/product.model';

describe('ProductCard', () => {
  const baseProduct: Product = {
    productId: 1,
    categoryId: 1,
    productName: 'Mechanical Keyboard',
    description: 'Compact RGB keyboard',
    price: 3499,
    imageUrl: null,
    isActive: true,
    categoryName: 'Accessories',
    stockQuantity: 7,
    isInStock: true
  };

  function createCard(
    product: Product,
    showAddToCart = true
  ): ComponentFixture<ProductCard> {
    const fixture = TestBed.createComponent(ProductCard);
    fixture.componentRef.setInput('product', product);
    fixture.componentRef.setInput('showAddToCart', showAddToCart);
    fixture.detectChanges();
    return fixture;
  }

  it('should render product details and stock availability', () => {
    const fixture = createCard(baseProduct);
    const text = fixture.nativeElement.textContent;

    expect(text).toContain('Mechanical Keyboard');
    expect(text).toContain('Accessories');
    expect(text).toContain('In Stock (7)');
  });

  it('should emit addToCart when button is clicked for in-stock product', () => {
    const fixture = createCard(baseProduct);
    const spy = vi.fn();
    fixture.componentInstance.addToCart.subscribe(spy);

    const button: HTMLButtonElement = fixture.nativeElement.querySelector(
      '.add-to-cart-button'
    );
    button.click();

    expect(spy).toHaveBeenCalledWith(baseProduct);
  });

  it('should disable Add to Cart and display Out of Stock when stockQuantity is 0', () => {
    const fixture = createCard({
      ...baseProduct,
      stockQuantity: 0,
      isInStock: false
    });

    const button: HTMLButtonElement = fixture.nativeElement.querySelector(
      '.add-to-cart-button'
    );

    expect(fixture.nativeElement.textContent).toContain('Out of Stock');
    expect(button.disabled).toBe(true);
  });
});
