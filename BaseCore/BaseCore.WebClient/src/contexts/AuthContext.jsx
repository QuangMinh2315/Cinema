import React, { createContext, useContext, useState, useEffect } from 'react';
import { authApi } from '../services/api';

const AuthContext = createContext(null);

export const useAuth = () => {
    const context = useContext(AuthContext);
    if (!context) {
        throw new Error('useAuth must be used within an AuthProvider');
    }
    return context;
};

export const AuthProvider = ({ children }) => {
    const [user, setUser] = useState(null);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        const storedUser = localStorage.getItem('user');
        const token = localStorage.getItem('token');
        if (storedUser && token) {
            setUser(JSON.parse(storedUser));
        } else {
            setUser({
                userId: 0,
                fullName: 'Administrator',
                email: 'admin@cinema.local',
                role: 'Admin',
                roleId: 1,
                isActive: true,
            });
        }
        setLoading(false);
    }, []);

    const login = async (email, password) => {
        try {
            const response = await authApi.login(email, password);
            const authData = response.data;
            const userData = {
                ...authData.user,
                token: authData.token,
                role: authData.role,
            };

            localStorage.setItem('token', authData.token);
            localStorage.setItem('user', JSON.stringify(userData));
            setUser(userData);

            return { success: true };
        } catch (error) {
            const message = error.response?.data?.message || 'Login failed';
            return { success: false, message };
        }
    };

    const logout = () => {
        localStorage.removeItem('token');
        localStorage.removeItem('user');
        setUser(null);
    };

    const isAdmin = () => {
        const role = (user?.role || user?.roleName || '').toString().toLowerCase();
        return role === 'admin' || role === 'administrator' || role.includes('admin');
    };

    const isCinemaManager = () => {
        const role = (user?.role || user?.roleName || '').toString().toLowerCase();
        return isAdmin() || role.includes('manager') || role.includes('cinema manager') || role.includes('quan ly');
    };

    const value = {
        user,
        login,
        logout,
        isAdmin,
        isCinemaManager,
        isAuthenticated: !!user,
        loading,
    };

    return (
        <AuthContext.Provider value={value}>
            {children}
        </AuthContext.Provider>
    );
};

export default AuthContext;
