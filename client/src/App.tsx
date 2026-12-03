import {Link} from "react-router";
import "./index.css";
import {useAuth} from "@/AuthContext.tsx";
import {LogoutButton} from "@/components/LogoutButton.tsx";

export function App() {
    const {user, isAuthenticated} = useAuth();

    return (
        <main className="app">
            <h1>Absence Resource Planning</h1>
            <p>Business Esbjerg</p>

            {isAuthenticated ? (
                <>
                    <p>Welcome, {user?.username}</p>
                    <LogoutButton />
                </>
            ) : (
                <Link to="/login">Log in</Link>
            )}
        </main>
    );
}

export default App;
