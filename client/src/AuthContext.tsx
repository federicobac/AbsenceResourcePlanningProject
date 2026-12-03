import type {UserDto} from "../Api.ts";
import {createContext, type ReactNode, useContext, useEffect, useState} from "react";
import {api, clearAuthToken, getAuthToken, setAuthToken} from "@/apiClient.ts";


type AuthContextType = {
    user: UserDto | null;
    isAuthenticated: boolean;
    isLoading: boolean;
    login: (token: string, user: UserDto) => void;
    logout: () => void;
};

const AuthContext = createContext<AuthContextType | undefined>(undefined);

type Props = {
    children: ReactNode;
}

export function AuthProvider({ children }: Props) {
    const [user, setUser] = useState<UserDto | null>(null);

    const [isLoading, setIsLoading] = useState(
        () => getAuthToken() !== null
    );

    useEffect(() => {
        if (!getAuthToken()) {
            return;
        }

        let cancelled = false;

        async function restoreSession() {
            try {
                const response = await api.api.userMe();

                if (!cancelled) {
                    setUser(response.data);

                    sessionStorage.setItem(
                        "user",
                        JSON.stringify(response.data));
                }
            } catch {
                if (!cancelled) {
                    clearAuthToken();
                    setUser(null);
                }
            } finally {
                if (!cancelled) {
                    setIsLoading(false);
                }
            }
        }

        restoreSession();

        return () => {
            cancelled = true;
        };
    }, []);

    function login(token: string, user: UserDto) {
        setAuthToken(token);

        sessionStorage.setItem(
            "user",
            JSON.stringify(user));

        setUser(user);
        setIsLoading(false);
    }

    function logout() {
        clearAuthToken();
        setUser(null);
        setIsLoading(false);
    }

    return (
        <AuthContext.Provider
            value={{
                user,
                isAuthenticated: user !== null,
                isLoading,
                login,
                logout
        }}
        >
            {children}
        </AuthContext.Provider>
    );
}

export function useAuth() {
    const context = useContext(AuthContext);

    if (!context) {
        throw new Error(
            "useAuth must be used within AuthProvider"
        );
    }

    return context;
}