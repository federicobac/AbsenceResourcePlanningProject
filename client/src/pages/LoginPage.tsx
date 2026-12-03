import {Link, useNavigate} from "react-router";
import {useAuth} from "@/AuthContext.tsx";
import {type FormEvent, useState} from "react";
import toast from "react-hot-toast";
import {api} from "@/apiClient.ts";

export function LoginPage () {
    const [username, setUsername] = useState('');
    const [password, setPassword] = useState('');
    const [isSubmitting, setIsSubmitting] = useState(false);

    const navigate = useNavigate();
    const {login} = useAuth();

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (!username.trim() || !password) {
            toast.error("Username and password are required");
            return;
        }
         setIsSubmitting(true);
        try {
            const response = await  api.api.userLogin({
                username: username.trim(),
                password
            });

            const {token, user} = response.data;
            if (!token || !user) {
                toast.error("Invalid login response");
                return;
            }

            login(token, user);

            toast.success(`Welcome,${user.username}!`);

            navigate("/", { replace: true });

        } catch (error) {
            if (error instanceof Response && error.status === 401) {
                toast.error("Invalid username or password");

            } else  {
                toast.error("Unable to log in. please try again");
                console.error(error);
            }
        } finally {
            setIsSubmitting(false);
        }

    }


    return (
        <main className="page-container">
            <div className="form-page">
                <h1>Business Esbjerg</h1>
                <h2>Login</h2>

                <form onSubmit={handleSubmit}>
                    <div className="form-field">
                        <label htmlFor="username">Username</label>

                        <input
                            id="username"
                            type="text"
                            value={username}
                            onChange={(event) =>
                                setUsername(event.target.value)
                            }
                            autoComplete="username"
                            required
                        />
                    </div>

                    <div className="form-field">
                        <label htmlFor="password">Password</label>

                        <input
                            id="password"
                            type="password"
                            value={password}
                            onChange={(event) =>
                                setPassword(event.target.value)
                            }
                            autoComplete="current-password"
                            required
                        />
                    </div>

                    <div className="form-actions">
                        <button
                            type="submit"
                            disabled={isSubmitting}
                        >
                            {isSubmitting ? "Logging in..." : "Log in"}
                        </button>
                    </div>
                </form>
            </div>
        </main>
    );
}