import {create} from "zustand";
import type { User } from "../types/User";

interface UserStore{
    user: User | null,
    permissions: string[],
    loading: boolean,
    setLoading: (arg0: boolean)=>void,
    setUser: (user: User | null, permissions?: string[])=> void,
    updateUser: (fields: Partial<User>)=>void
}

const useUser = create<UserStore>((set)=>({
    user: null,
    permissions: [],
    loading: true,
    setUser: (user, permissions)=> set((state) => ({
        user,
        permissions: user ? (permissions ?? state.permissions) : [],
    })),
    setLoading: (loading)=> set({loading}),
    updateUser: (fields)=>{
         set((state) => ({
            user: state.user
                ? { ...state.user, ...fields }
                : null,
        }))
    }
}));

export {useUser};