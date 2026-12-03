import { type FormEvent, useState } from "react";
import { useNavigate } from "react-router";
import toast from "react-hot-toast";

import { api } from "@/apiClient.ts";
import { useAuth } from "@/AuthContext.tsx";

export function LoginPage() {
    const [username, setUsername] = useState("");
    const [password, setPassword] = useState("");
    const [isSubmitting, setIsSubmitting] = useState(false);

    const navigate = useNavigate();
    const { login } = useAuth();

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (!username.trim() || !password) {
            toast.error("Username and password are required");
            return;
        }

        setIsSubmitting(true);

        try {
            const response = await api.api.userLogin({
                username: username.trim(),
                password
            });

            const { token, user } = response.data;

            if (!token || !user) {
                toast.error("Invalid login response");
                return;
            }

            login(token, user);

            toast.success(`Welcome, ${user.username}!`);

            navigate("/", { replace: true });

        } catch (error) {
            if (error instanceof Response && error.status === 401) {
                toast.error("Invalid username or password");
            } else {
                toast.error("Unable to log in. Please try again.");
                console.error(error);
            }
        } finally {
            setIsSubmitting(false);
        }
    }

    return (
        <main className="page-container">
            <section
                className="form-page"
                aria-labelledby="login-title"
            >
                <div className="user-summary">
                    <div className="brand-mark" aria-hidden="true">
                        B
                    </div>

                    <strong>Business Esbjerg</strong>
                </div>

                <p className="eyebrow">
                    Welcome back
                </p>

                <h1 id="login-title">
                    Sign in to your account
                </h1>

                <h2>
                    Use your Business Esbjerg account to continue.
                </h2>

                <form onSubmit={handleSubmit}>
                    <div className="form-field">
                        <label htmlFor="username">
                            Username
                        </label>

                        <input
                            id="username"
                            type="text"
                            value={username}
                            onChange={(event) =>
                                setUsername(event.target.value)
                            }
                            autoComplete="username"
                            placeholder="Enter your username"
                            required
                        />
                    </div>

                    <div className="form-field">
                        <label htmlFor="password">
                            Password
                        </label>

                        <input
                            id="password"
                            type="password"
                            value={password}
                            onChange={(event) =>
                                setPassword(event.target.value)
                            }
                            autoComplete="current-password"
                            placeholder="Enter your password"
                            required
                        />
                    </div>

                    <div className="form-actions">
                        <button
                            type="submit"
                            disabled={isSubmitting}
                        >
                            {isSubmitting
                                ? "Signing in..."
                                : "Sign in"}
                        </button>
                    </div>
                </form>

                <small className="muted">
                    Business Esbjerg · Secure employee access
                </small>
            </section>
        </main>
    );
}