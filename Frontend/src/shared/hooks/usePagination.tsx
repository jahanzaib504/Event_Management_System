import { useQuery } from "@tanstack/react-query";
import { useState } from "react"
import type { ApiResponse } from "../types/ApiResponse";
import type { PaginationResponse } from "../types/PaginationResponse";

interface PaginationInterface<T>{
    keys: readonly unknown[];
    page?: number,
    pageSize?: number,
    fn: (page: number, pageSize: number) => Promise<ApiResponse<PaginationResponse<T>>>
}

export const usePagination = <T, >(initial: PaginationInterface<T>) =>{
    const paginationKey = JSON.stringify(initial.keys);
    const [pageState, setPageState] = useState({ key: paginationKey, page: initial.page ?? 1 });
    const page = pageState.key === paginationKey ? pageState.page : 1;
    const setPage = (nextPage: number) => setPageState({ key: paginationKey, page: nextPage });
    const pageSize = initial.pageSize ?? 8;

    const { data, isPending, isError } = useQuery<ApiResponse<PaginationResponse<T>>, Error, PaginationResponse<T>>({
        queryKey: [...initial.keys, page, pageSize], 
        queryFn: () => initial.fn(page, pageSize),
        select: ({ data, message }) => {
            console.info(message);
            return data;
        }
    });
    
    const totalCount = data?.totalCount ?? 0;

    const prevButton = <button disabled={isPending || isError || (page - 1 < 1)} onClick={() => page > 1 && setPage(page - 1)}>Prev</button>;
    const nextButton = <button disabled={isPending || isError || (page * pageSize >= totalCount)} onClick={() => page * pageSize < totalCount && setPage(page + 1)}>Next</button>;

    return { data, prevButton, nextButton, page, pageSize, isPending, isError, totalCount };
}