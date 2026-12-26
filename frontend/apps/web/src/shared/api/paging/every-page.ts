export interface ReadPage<T> {
  readonly items?: T[] | null | undefined;
  readonly totalPages?: number | null | undefined;
}

export async function everyPage<T>(read: (page: number) => Promise<ReadPage<T>>): Promise<T[]> {
  const first = await read(1);
  const rest = await Promise.all(
    Array.from({ length: Math.max((first.totalPages ?? 1) - 1, 0) }, (_, index) => read(index + 2)),
  );
  return [first, ...rest].flatMap((page) => page.items ?? []);
}
