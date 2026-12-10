'use client';

import React from 'react';
import Link from 'next/link';
import { useParams, useRouter } from 'next/navigation';
import { toast } from 'sonner';
import { Trash2 } from 'lucide-react';
import { useDeleteProduct, useProduct } from '@/modules/products/hooks/useProducts';
import { ProductForm } from '@/modules/products/components/ProductForm';
import { Button } from '@/components/ui/button';
import { useAuthStore } from '@/stores/auth.store';
import { getApiErrorMessage } from '@/lib/api-error';

export default function EditProductPage() {
  const params = useParams();
  const router = useRouter();
  const id = params.id as string;
  const { data: product, isLoading, isError } = useProduct(id);
  const deleteProduct = useDeleteProduct();
  const isAdmin = useAuthStore((state) => state.user?.role === 'Admin');

  const handleDelete = async () => {
    if (!product) return;
    if (!window.confirm(`Excluir o produto "${product.name}"? Esta ação não pode ser desfeita pela interface.`)) return;

    try {
      await deleteProduct.mutateAsync(product.id);
      toast.success('Produto excluído com sucesso!');
      router.push('/products');
    } catch (error) {
      toast.error('Não foi possível excluir o produto', {
        description: getApiErrorMessage(error, 'Tente novamente.'),
      });
    }
  };

  if (isLoading) {
    return <div className="p-8">Carregando detalhes do produto...</div>;
  }

  if (isError || !product) {
    return (
      <div className="p-8">
        <h2 className="text-2xl font-bold text-red-600">Erro</h2>
        <p>Não foi possível carregar o produto.</p>
        <Link href="/products" className="mt-4 inline-block text-blue-600 hover:underline">Voltar para a lista</Link>
      </div>
    );
  }

  return (
    <div className="flex-1 space-y-4 p-4 md:p-8 pt-6">
      <div className="flex items-center justify-between gap-4">
        <div>
          <h2 className="text-3xl font-bold tracking-tight">{isAdmin ? 'Editar Produto' : 'Detalhes do Produto'}</h2>
          <p className="text-muted-foreground">
            Estoque atual: <strong>{product.currentStock}</strong> · Estoque mínimo: {product.minimumStock}
          </p>
        </div>
        {isAdmin && (
          <Button variant="destructive" onClick={handleDelete} disabled={deleteProduct.isPending}>
            <Trash2 className="mr-2 h-4 w-4" />
            {deleteProduct.isPending ? 'Excluindo...' : 'Excluir'}
          </Button>
        )}
      </div>

      {isAdmin ? (
        <div className="mt-8">
          <ProductForm product={product} />
        </div>
      ) : (
        <div className="mt-8 rounded-md border p-6 max-w-2xl bg-card">
          <dl className="grid grid-cols-1 gap-x-4 gap-y-6 sm:grid-cols-2">
            <Detail label="Nome" value={product.name} />
            <Detail label="SKU" value={product.sku} />
            <Detail label="Descrição" value={product.description} wide />
            <Detail
              label="Preço"
              value={new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(product.price)}
            />
            <Detail label="Código de Barras" value={product.barcode || '-'} />
            <Detail label="Unidade de Medida" value={product.unitMeasure} />
            <Detail label="Categoria" value={product.categoryName} />
          </dl>
          <p className="mt-6 text-sm text-muted-foreground">Somente administradores podem editar produtos.</p>
          <Link href="/products" className="mt-4 inline-block">
            <Button variant="outline">Voltar</Button>
          </Link>
        </div>
      )}
    </div>
  );
}

function Detail({ label, value, wide }: { label: string; value: React.ReactNode; wide?: boolean }) {
  return (
    <div className={wide ? 'sm:col-span-2' : 'sm:col-span-1'}>
      <dt className="text-sm font-medium text-muted-foreground">{label}</dt>
      <dd className="mt-1 text-sm">{value}</dd>
    </div>
  );
}
