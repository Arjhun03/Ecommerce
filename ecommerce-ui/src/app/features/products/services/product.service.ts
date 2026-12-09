
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

import {
  Product,
  CreateProduct,
  UpdateProduct,
  ProductSearchParams,
  PagedResult
} from '../models/product.model';

import { API_BASE_URL } from '../../../core/services/api-config.service';

@Injectable({
  providedIn: 'root'
})
export class ProductService {

  private readonly http = inject(HttpClient);

  private readonly apiUrl = `${API_BASE_URL}/products`;

  getAll(categoryId?: number): Observable<Product[]> {
    let params = new HttpParams();

    if (categoryId !== undefined) {
      params = params.set('categoryId', categoryId);
    }

    return this.http.get<Product[]>(this.apiUrl, { params });
  }

  searchProducts(query: ProductSearchParams): Observable<PagedResult<Product>> {
    let params = new HttpParams()
      .set('pageNumber', query.pageNumber)
      .set('pageSize', query.pageSize);

    if (query.search && query.search.trim()) {
      params = params.set('search', query.search.trim());
    }

    if (query.categoryId !== undefined && query.categoryId !== null) {
      params = params.set('categoryId', query.categoryId);
    }

    if (query.minPrice !== undefined && query.minPrice !== null) {
      params = params.set('minPrice', query.minPrice);
    }

    if (query.maxPrice !== undefined && query.maxPrice !== null) {
      params = params.set('maxPrice', query.maxPrice);
    }

    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
    }

    if (query.sortOrder) {
      params = params.set('sortOrder', query.sortOrder);
    }

    if (query.activeOnly !== undefined) {
      params = params.set('activeOnly', query.activeOnly);
    }

    return this.http.get<PagedResult<Product>>(this.apiUrl, { params });
  }

  getById(id: number): Observable<Product> {
    return this.http.get<Product>(`${this.apiUrl}/${id}`);
  }

  create(product: CreateProduct): Observable<Product> {
    return this.http.post<Product>(this.apiUrl, product);
  }

  update(id: number, product: UpdateProduct): Observable<Product> {
    return this.http.put<Product>(`${this.apiUrl}/${id}`, product);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }
}
