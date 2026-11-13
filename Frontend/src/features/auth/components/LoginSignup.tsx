import { useState, type FormEvent } from 'react';
import { ArrowLeft, CalendarDays, LockKeyhole, Mail, UserRound } from 'lucide-react';
import { Link, useNavigate } from 'react-router';
import toast from 'react-hot-toast';
import InputField from '../../../shared/components/FormFields/InputField';
import { login, register } from '../../../services/authService';
import { useUser } from '../../../shared/store/userStore';

interface LoginSignupProps {
  isLoginPage?: boolean;
}

function getErrorMessage(error: unknown) {
  if (typeof error === 'object' && error !== null && 'response' in error) {
    const response = (error as { response?: { data?: { message?: string; title?: string } } }).response;
    const message = response?.data?.message ?? response?.data?.title;
    if (message) return message;
  }
  return error instanceof Error ? error.message : 'Something went wrong. Please try again.';
}

export default function LoginSignup({ isLoginPage = false }: LoginSignupProps) {
  const [values, setValues] = useState({ fullName: '', email: '', password: '' });
  const [submitting, setSubmitting] = useState(false);
  const setUser = useUser((state) => state.setUser);
  const navigate = useNavigate();

  const update = (field: keyof typeof values, value: string) =>
    setValues((current) => ({ ...current, [field]: value }));

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!isLoginPage && values.fullName.trim().length === 0) {
      toast.error('Enter your full name.');
      return;
    }
    if (values.password.length < 8) {
      toast.error('Password must be at least 8 characters.');
      return;
    }

    setSubmitting(true);
    try {
      const response = isLoginPage
        ? await login({ email: values.email, password: values.password })
        : await register({ email: values.email, fullName: values.fullName.trim(), password: values.password });
      const auth = response.data;
      localStorage.setItem('token', auth.token);
      localStorage.setItem('expiresAt', auth.expiresAt);
      localStorage.setItem('permissions', JSON.stringify(auth.permissions));
      setUser(auth.user, auth.permissions);
      toast.success(response.message);
      navigate('/dashboard', { replace: true });
    } catch (error) {
      toast.error(getErrorMessage(error), { duration: 5000 });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <main className="auth-page">
      <div className="auth-orb auth-orb-one" />
      <div className="auth-orb auth-orb-two" />
      <Link to="/" className="auth-back"><ArrowLeft size={17} /> Back to events</Link>
      <section className="auth-card">
        <div className="auth-brand"><span className="brand-mark"><CalendarDays size={20} /></span> Gatherly</div>
        <p className="eyebrow">{isLoginPage ? 'WELCOME BACK' : 'JOIN THE COMMUNITY'}</p>
        <h1>{isLoginPage ? 'Find your next moment.' : 'Make your next move.'}</h1>
        <p className="auth-copy">
          {isLoginPage ? 'Sign in to discover events and manage your bookings.' : 'Create an account to reserve tickets and save the events you love.'}
        </p>
        <form className="auth-form" onSubmit={submit}>
          {!isLoginPage && (
            <InputField
              label="Full name"
              name="fullName"
              value={values.fullName}
              error={null}
              placeholder="Your name"
              autoComplete="name"
              required
              icon={<UserRound size={17} />}
              handleChange={(value) => update('fullName', value)}
            />
          )}
          <InputField
            label="Email address"
            name="email"
            type="email"
            value={values.email}
            error={null}
            placeholder="you@example.com"
            autoComplete="email"
            required
            icon={<Mail size={17} />}
            handleChange={(value) => update('email', value)}
          />
          <InputField
            label="Password"
            name="password"
            type="password"
            value={values.password}
            error={null}
            placeholder="At least 8 characters"
            autoComplete={isLoginPage ? 'current-password' : 'new-password'}
            minLength={8}
            required
            icon={<LockKeyhole size={17} />}
            handleChange={(value) => update('password', value)}
          />
          <button type="submit" className="button button-primary auth-submit" disabled={submitting}>
            {submitting ? 'Please wait…' : isLoginPage ? 'Sign in' : 'Create account'}
          </button>
        </form>
        <p className="auth-switch">
          {isLoginPage ? 'New to Gatherly?' : 'Already have an account?'}{' '}
          <Link to={isLoginPage ? '/register' : '/login'}>{isLoginPage ? 'Create an account' : 'Sign in'}</Link>
        </p>
      </section>
    </main>
  );
}
