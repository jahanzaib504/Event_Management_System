import { useState, type FormEvent } from 'react';
import { ArrowLeft, CalendarDays, LockKeyhole, Mail, UserRound } from 'lucide-react';
import { Link, useNavigate } from 'react-router';
import toast from 'react-hot-toast';
import InputField from '../../../shared/components/FormFields/InputField';
import { login, register } from '../../../services/authService';
import { useUser } from '../../../shared/store/userStore';
import { getApiErrorMessage } from '../../../utils/getApiErrorMessage';
import { eyebrowStyles, primaryButtonStyles } from '../../../shared/styles';

interface LoginSignupProps {
  isLoginPage?: boolean;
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
      toast.error(getApiErrorMessage(error, 'Something went wrong. Please try again.'), { duration: 5000 });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <main className="relative grid min-h-screen place-items-center overflow-hidden bg-[#242333] px-5 py-11">
      <div className="absolute -right-40 -top-[150px] size-[480px] rounded-full bg-[radial-gradient(circle,rgb(114_88_210_/_32%),transparent_68%)] blur-[1px]" />
      <div className="absolute -bottom-[210px] -left-[190px] size-[440px] rounded-full bg-[radial-gradient(circle,rgb(190_113_108_/_23%),transparent_70%)] blur-[1px]" />
      <Link to="/" className="absolute left-[max(28px,calc((100vw-1090px)/2))] top-7 inline-flex items-center gap-[7px] text-xs text-[#cbc9d4] hover:text-white max-[650px]:left-5 max-[650px]:top-[18px]"><ArrowLeft size={17} /> Back to events</Link>
      <section className="relative z-[1] w-[min(430px,100%)] rounded-[19px] border border-white/35 bg-white p-[34px] shadow-[0_35px_100px_rgb(0_0_0_/_22%)] max-[650px]:px-[23px] max-[650px]:py-7">
        <div className="mb-[31px] flex items-center gap-[9px] text-[17px] font-extrabold tracking-[-.05em]"><span className="grid size-[35px] place-items-center rounded-[11px] bg-[#efeaff] text-violet"><CalendarDays size={20} /></span> Gatherly</div>
        <p className={`${eyebrowStyles} text-violet`}>{isLoginPage ? 'WELCOME BACK' : 'JOIN THE COMMUNITY'}</p>
        <h1 className="mb-2 mt-0 text-[28px] font-semibold leading-[1.1] tracking-[-.06em]">{isLoginPage ? 'Find your next moment.' : 'Make your next move.'}</h1>
        <p className="mb-[23px] mt-0 text-xs leading-[1.65] text-muted">
          {isLoginPage ? 'Sign in to discover events and manage your bookings.' : 'Create an account to reserve tickets and save the events you love.'}
        </p>
        <form className="grid gap-4 [&_label]:block [&_label>div]:relative" onSubmit={submit}>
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
          <button type="submit" className={`${primaryButtonStyles} mt-[3px] w-full`} disabled={submitting}>
            {submitting ? 'Please wait…' : isLoginPage ? 'Sign in' : 'Create account'}
          </button>
        </form>
        <p className="mb-0 mt-[19px] text-center text-[11px] text-muted">
          {isLoginPage ? 'New to Gatherly?' : 'Already have an account?'}{' '}
          <Link className="font-bold text-violet" to={isLoginPage ? '/register' : '/login'}>{isLoginPage ? 'Create an account' : 'Sign in'}</Link>
        </p>
      </section>
    </main>
  );
}
